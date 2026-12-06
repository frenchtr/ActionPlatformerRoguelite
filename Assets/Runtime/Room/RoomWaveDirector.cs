using System.Collections;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.SceneManagement;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Encounter (combat) director for a spatial room shell.
    /// <para>
    /// Folder note: <c>Assets/Runtime/Rooms</c> = place/shell; <c>Assets/Runtime/Room</c> = encounter/waves.
    /// Prefer <see cref="IRoomIdentity"/> from the parent shell for <see cref="RoomId"/>.
    /// </para>
        /// Prefetch may load Horde scenes early. Encounters stay <see cref="IDormantEncounter">dormant</see>
        /// until the run unlocks the room (preceding Gate) or <see cref="startOnEnable"/> begins immediately.
        /// </summary>
    public class RoomWaveDirector : MonoBehaviour, IDormantEncounter
    {
        [SerializeField]
        private string roomId = "FirstArena";

        [SerializeField]
        private RoomModule room;

        [SerializeField]
        private GameObject enemyPrefab;

        [SerializeField]
        [Tooltip("Candidate places one enemy can spawn. A wave uses at most 60% of these, one enemy per chosen point. Keep points about 1.25 apart, and place enough that the largest wave still leaves points empty.")]
        private Transform[] spawnPoints;

        [SerializeField]
        private WaveDefinition[] waves =
        {
            new() { Count = 3, DelayBeforeSpawn = 0.5f },
            new() { Count = 5, DelayBeforeSpawn = 1f },
            new() { Count = 7, DelayBeforeSpawn = 1.25f },
        };

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private bool startOnEnable = true;

        [SerializeField]
        private bool beginOnRoomEnter;

        [SerializeField]
        [Tooltip("When enabled, waves loop forever and RoomCleared is never published (testing).")]
        private bool endlessMode;

        [SerializeField]
        [Min(0f)]
        private float telegraphSeconds = SpawnTelegraphTiming.WarningSeconds;

        [SerializeField]
        private SquadCoordinator squadCoordinator;

        private WaveEncounterState state;
        private readonly EncounterClearTracker clearTracker = new();
        private SpawnTelegraphView telegraphView;
        private WaveSpawnLayout.SpawnPose[] pendingPoses;
        private System.Random random;
        private bool telegraphShown;
        private bool releasing;
        private WaveDefinition releasingWave;
        private int spawnedThisRelease;
        private bool hasBegun;

        private ISignalBus Bus => this.signalBus != null
            ? this.signalBus
            : ApplicationManager.Instance?.Service?.SignalBus;

        public string RoomId => this.roomId;

        public bool IsCleared => this.state != null && this.state.IsCleared;

        public bool EndlessMode => this.endlessMode;

        public int AliveCount => this.state?.AliveCount ?? 0;

        public int WaveIndex => this.state?.WaveIndex ?? -1;

        public bool HasBegun => this.hasBegun;

        public bool IsDormant => !this.hasBegun;

        private void Awake()
        {
            if (this.room == null)
            {
                this.room = EncounterRoomResolver.Resolve(this);
            }

            if (this.squadCoordinator == null)
            {
                this.squadCoordinator = this.GetComponent<SquadCoordinator>()
                    ?? this.GetComponentInParent<SquadCoordinator>();
            }

            this.SyncRoomIdFromIdentity();
            this.clearTracker.Configure(this.Bus, this.roomId);
        }

        public void Wake()
        {
            this.BeginEncounter();
        }

        /// <summary>
        /// Prefers the spatial shell's <see cref="IRoomIdentity.RoomId"/> so clear/gold/elite filters share one source.
        /// </summary>
        public void SyncRoomIdFromIdentity()
        {
            IRoomIdentity identity = this.room;
            if (identity == null)
            {
                identity = this.GetComponentInParent<IRoomIdentity>(true);
            }

            if (identity != null && !string.IsNullOrEmpty(identity.RoomId))
            {
                this.roomId = identity.RoomId;
                this.clearTracker.SetRoomId(this.roomId);
            }
        }

        private void OnEnable()
        {
            this.Bus?.Subscribe<DiedSignal>(this.OnDied);

            if (this.startOnEnable)
            {
                this.room?.UnlockInhabitants();
                this.BeginEncounter();
                return;
            }

            if (this.room != null && this.beginOnRoomEnter)
            {
                this.room.PlayerEntered += this.OnRoomPlayerEntered;
            }
        }

        private IEnumerator Start()
        {
            if (this.hasBegun || this.startOnEnable || !this.beginOnRoomEnter)
            {
                yield break;
            }

            // Additive loads place the module at the origin before ModuleStreamer snaps
            // it onto the chain. Checking IsPlayerInside that same frame false-triggers
            // against the Hub player — wait for align to settle first.
            yield return null;
            yield return null;

            if (!this.hasBegun
                && this.room != null
                && this.room.InhabitantsUnlocked
                && this.room.IsPlayerInside())
            {
                this.BeginEncounter();
            }
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DiedSignal>(this.OnDied);

            if (this.room != null)
            {
                this.room.PlayerEntered -= this.OnRoomPlayerEntered;
            }

            this.ClearTelegraph();
        }

        private void Update()
        {
            if (this.state == null || this.state.IsCleared)
            {
                this.PublishClearedIfNeeded();
                return;
            }

            this.TickEncounter(Time.deltaTime);
        }

        private void TickEncounter(float deltaTime)
        {
            if (this.state == null || this.state.IsCleared)
            {
                this.PublishClearedIfNeeded();
                return;
            }

            this.EnsureTelegraphShown();
            this.state.Tick(deltaTime);
            if (this.telegraphShown && this.telegraphView != null)
            {
                this.telegraphView.Advance(deltaTime);
            }

            if (this.state.TryConsumeSpawn(out var wave))
            {
                if (this.telegraphShown && this.telegraphView != null)
                {
                    this.releasing = true;
                    this.releasingWave = wave;
                    this.spawnedThisRelease = 0;
                    this.SpawnReady(wave);
                }
                else
                {
                    this.SpawnWave(wave);
                }
            }
            else if (this.releasing)
            {
                this.SpawnReady(this.releasingWave);
            }

            this.telegraphView?.Tick(deltaTime);
            this.PublishClearedIfNeeded();
        }

        public void BeginEncounter()
        {
            if (this.hasBegun)
            {
                return;
            }

            this.hasBegun = true;
            this.clearTracker.Configure(this.Bus, this.roomId);
            this.clearTracker.Reset();
            this.ClearTelegraph();
            this.state = new WaveEncounterState(
                this.waves,
                this.endlessMode,
                this.telegraphSeconds,
                skipOpeningWaveDelay: this.telegraphSeconds > 0f);
            this.state.Start();
            Debug.Log(
                $"[RoomWaveDirector] {this.roomId} encounter started ({this.waves.Length} waves, endless={this.endlessMode})",
                this);
        }

        /// <summary>Debug: kill every non-player <see cref="KillableBehaviour"/> in this director's scene.</summary>
        public int DebugKillEnemies()
        {
            var killed = 0;
            var killables = FindObjectsByType<KillableBehaviour>(FindObjectsSortMode.None);
            for (var i = 0; i < killables.Length; i++)
            {
                var killable = killables[i];
                if (!this.IsDirectorSceneEnemy(killable))
                {
                    continue;
                }

                if (killable.Killable == null || killable.IsKilled)
                {
                    continue;
                }

                killable.Killable.Kill();
                killed++;
            }

            return killed;
        }

        /// <summary>
        /// Debug: remove living wave members without death signals, then advance the wave state once.
        /// </summary>
        public string DebugSkipWave()
        {
            if (this.state == null || this.state.IsCleared)
            {
                return $"{this.roomId}: no active wave to skip.";
            }

            // Destroy silently so OnDied does not also advance the wave state.
            var removed = this.DestroyEnemiesSilent();
            this.clearTracker.ClearAlive();
            this.ClearTelegraph();
            this.state.ForceAdvanceWave();
            this.PublishClearedIfNeeded();
            return $"{this.roomId}: skipped wave (removed={removed}, waveIndex={this.state.WaveIndex}, cleared={this.state.IsCleared}).";
        }

        private int DestroyEnemiesSilent()
        {
            var removed = 0;
            var killables = FindObjectsByType<KillableBehaviour>(FindObjectsSortMode.None);
            for (var i = 0; i < killables.Length; i++)
            {
                var killable = killables[i];
                if (!this.IsDirectorSceneEnemy(killable))
                {
                    continue;
                }

                Destroy(killable.gameObject);
                removed++;
            }

            return removed;
        }

        private bool IsDirectorSceneEnemy(KillableBehaviour killable)
        {
            if (killable == null || killable.gameObject.scene != this.gameObject.scene)
            {
                return false;
            }

            return killable.GetComponentInParent<PlayerCharacter.PlayerCharacter>() == null;
        }

        private void OnRoomPlayerEntered(RoomModule entered)
        {
            // Room enter alone must not wake prefetch-loaded rooms before the preceding Gate.
            if (this.room != null && !this.room.InhabitantsUnlocked)
            {
                return;
            }

            this.BeginEncounter();
        }

        private void SpawnWave(WaveDefinition wave)
        {
            if (!this.CanSpawn())
            {
                return;
            }

            var poses = this.SelectPoses(wave.Count);
            if (poses.Length == 0)
            {
                Debug.LogError($"[RoomWaveDirector] {this.roomId} missing prefab or spawn points", this);
                return;
            }

            this.ReconcileSpawnedCount(wave, poses.Length);
            this.LogWave(poses.Length);
            for (var i = 0; i < poses.Length; i++)
            {
                this.SpawnOne(wave, i, poses[i]);
            }
        }

        private void SpawnReady(WaveDefinition wave)
        {
            if (this.telegraphView == null || !this.CanSpawn())
            {
                return;
            }

            var ready = this.telegraphView.CollectReady();
            if (ready.Count == 0)
            {
                return;
            }

            var indices = new int[ready.Count];
            for (var i = 0; i < ready.Count; i++)
            {
                indices[i] = ready[i];
            }

            var planned = this.pendingPoses != null ? this.pendingPoses.Length : wave.Count;
            if (this.spawnedThisRelease == 0)
            {
                this.ReconcileSpawnedCount(wave, planned);
                this.LogWave(planned);
            }

            for (var i = 0; i < indices.Length; i++)
            {
                var index = indices[i];
                var pose = this.PoseAt(index);
                if (this.telegraphView.TryCopyPosition(index, out var marked))
                {
                    pose = new WaveSpawnLayout.SpawnPose(marked, pose.Rotation);
                }

                this.SpawnOne(wave, index, pose);
                this.telegraphView.BeginFade(index, SpawnTelegraphTiming.FadeSeconds, deferTick: true);
                this.spawnedThisRelease++;
            }

            if (this.spawnedThisRelease >= planned)
            {
                this.releasing = false;
                this.telegraphShown = false;
                this.pendingPoses = null;
            }
        }

        private bool CanSpawn()
        {
            if (this.enemyPrefab == null || this.spawnPoints == null || this.spawnPoints.Length == 0)
            {
                Debug.LogError($"[RoomWaveDirector] {this.roomId} missing prefab or spawn points", this);
                return false;
            }

            return true;
        }

        private void LogWave(int spawned)
        {
            var absoluteWave = this.state.AbsoluteWaveIndex;
            Debug.Log(
                $"[RoomWaveDirector] {this.roomId} spawning wave {absoluteWave + 1}" +
                (this.endlessMode ? $" (loop {this.state.LoopsCompleted + 1})" : $"/{this.waves.Length}") +
                $" count={spawned}",
                this);
        }

        private WaveSpawnLayout.SpawnPose[] SelectPoses(int count)
        {
            this.random ??= new System.Random();
            return WaveSpawnLayout.Select(this.spawnPoints, count, this.random);
        }

        private WaveSpawnLayout.SpawnPose PoseAt(int index)
        {
            if (this.pendingPoses != null && index >= 0 && index < this.pendingPoses.Length)
            {
                return this.pendingPoses[index];
            }

            var point = this.spawnPoints[index % this.spawnPoints.Length];
            var position = point.position;
            position.y += WaveSpawnLayout.DefaultSpawnLift;
            return new WaveSpawnLayout.SpawnPose(position, point.rotation);
        }

        private void ReconcileSpawnedCount(WaveDefinition wave, int spawned)
        {
            if (this.state == null || spawned <= 0 || spawned >= wave.Count)
            {
                return;
            }

            Debug.Log(
                $"[RoomWaveDirector] {this.roomId} wave asked for {wave.Count} enemies. Spawning {spawned} so at most {WaveSpawnLayout.MaxUsePercent}% of the spawn points are used.",
                this);
            this.state.NoteSpawned(spawned);
        }

        private void SpawnOne(WaveDefinition wave, int index, WaveSpawnLayout.SpawnPose pose)
        {
            var position = pose.Position;
            var rotation = pose.Rotation;
            var instance = Instantiate(this.enemyPrefab, position, rotation);
            var absoluteWave = this.state.AbsoluteWaveIndex;
            instance.name = $"{this.enemyPrefab.name}_W{absoluteWave}_{index}";

            // Additive chain unloads rooms by scene — keep spawns in the director scene
            // so Horde enemies do not leak into Gameplay/active and survive unload.
            if (instance.scene != this.gameObject.scene)
            {
                SceneManager.MoveGameObjectToScene(instance, this.gameObject.scene);
            }

            SyncSpawnedMotor(instance, position, rotation);

            if (instance.TryGetComponent<HealthBehaviour>(out var healthBehaviour))
            {
                this.clearTracker.Register(healthBehaviour.GetEntityId());
            }
            else
            {
                Debug.LogError(
                    $"[RoomWaveDirector] {instance.name} spawned without HealthBehaviour — wave clear will stall",
                    instance);
            }

            var playerRoot = this.playerService?.Player?.Root;
            if (playerRoot != null && instance.TryGetComponent<IPlayerTargetContext>(out var targetContext))
            {
                targetContext.SetPlayerTarget(playerRoot);
            }

            if (wave.Count > 1)
            {
                var activeCoordinator = this.squadCoordinator;
                if (activeCoordinator == null)
                {
                    activeCoordinator = this.GetComponent<SquadCoordinator>()
                        ?? this.gameObject.AddComponent<SquadCoordinator>();
                    this.squadCoordinator = activeCoordinator;
                }

                if (instance.TryGetComponent<SquadMemberSensor>(out var squadMember))
                {
                    activeCoordinator.Register(squadMember);
                }
            }
        }

        private void EnsureTelegraphShown()
        {
            if (this.telegraphShown
                || this.state == null
                || !this.state.IsWaitingToSpawn
                || this.telegraphSeconds <= 0f)
            {
                return;
            }

            if (!this.state.TryPeekPendingWave(out var wave))
            {
                return;
            }

            // Markers exist only for the points this wave will use. Empty points stay dark.
            this.pendingPoses = this.SelectPoses(wave.Count);
            if (this.pendingPoses.Length == 0)
            {
                return;
            }

            var positions = new Vector3[this.pendingPoses.Length];
            for (var i = 0; i < this.pendingPoses.Length; i++)
            {
                positions[i] = this.pendingPoses[i].Position;
            }

            var coverRadius = SpawnTelegraphTiming.MeasureCoverRadius(this.enemyPrefab);
            this.spawnedThisRelease = 0;
            this.releasing = false;
            this.EnsureView().Begin(
                positions,
                coverRadius,
                SpawnTelegraphTiming.CircleDiameter,
                SpawnTelegraphTiming.PillarHeight,
                this.telegraphSeconds,
                SpawnTelegraphTiming.StaggerSeconds);
            this.telegraphShown = true;
        }

        private SpawnTelegraphView EnsureView()
        {
            if (this.telegraphView != null)
            {
                return this.telegraphView;
            }

            var viewObject = new GameObject("SpawnTelegraph");
            viewObject.transform.SetParent(this.transform, false);
            this.telegraphView = viewObject.AddComponent<SpawnTelegraphView>();
            return this.telegraphView;
        }

        private void ClearTelegraph()
        {
            this.telegraphView?.Clear();
            this.telegraphShown = false;
            this.releasing = false;
            this.spawnedThisRelease = 0;
            this.pendingPoses = null;
        }

        private void OnDied(DiedSignal signal)
        {
            if (this.state == null || !this.clearTracker.TryConsumeDeath(signal))
            {
                return;
            }

            this.state.NotifyEnemyDied();
            Debug.Log(
                $"[RoomWaveDirector] {this.roomId} enemy died; alive={this.state.AliveCount} wave={this.state.WaveIndex} waitingSpawn={this.state.IsWaitingToSpawn} cleared={this.state.IsCleared}",
                this);
            this.PublishClearedIfNeeded();
        }

        private void PublishClearedIfNeeded()
        {
            if (!this.clearTracker.TryPublishCleared(
                    isCleared: this.state != null && this.state.IsCleared,
                    suppressPublish: this.endlessMode))
            {
                return;
            }

            Debug.Log($"[RoomWaveDirector] {this.roomId} CLEARED", this);
        }

        private static void SyncSpawnedMotor(GameObject instance, Vector3 position, Quaternion rotation)
        {
            var motor = instance.GetComponent<KinematicCharacterMotor>()
                        ?? instance.GetComponentInChildren<KinematicCharacterMotor>(true);
            if (motor == null)
            {
                return;
            }

            if (motor.Transform != null)
            {
                motor.SetPositionAndRotation(position, rotation, bypassInterpolation: true);
            }
            else
            {
                motor.InitialTickPosition = position;
                motor.InitialTickRotation = rotation;
            }
        }
    }
}
