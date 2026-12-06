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
        private Vector3[] pendingPositions;
        private bool telegraphShown;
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
            if (this.telegraphShown && this.state.IsWaitingToSpawn)
            {
                this.telegraphView.SetGrowth(this.state.PreSpawnProgress);
            }

            var startedFade = false;
            if (this.state.TryConsumeSpawn(out var wave))
            {
                if (this.telegraphView != null && this.pendingPositions != null)
                {
                    this.telegraphView.CopyMarkerPositions(this.pendingPositions);
                }

                this.SpawnWave(wave);
                if (this.telegraphShown && this.telegraphView != null)
                {
                    this.telegraphView.BeginFade(SpawnTelegraphTiming.FadeSeconds);
                    startedFade = true;
                }

                this.telegraphShown = false;
                this.pendingPositions = null;
            }

            if (!startedFade)
            {
                this.telegraphView?.Tick(deltaTime);
            }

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
            this.state = new WaveEncounterState(this.waves, this.endlessMode, this.telegraphSeconds);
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
            if (this.enemyPrefab == null || this.spawnPoints == null || this.spawnPoints.Length == 0)
            {
                Debug.LogError($"[RoomWaveDirector] {this.roomId} missing prefab or spawn points", this);
                return;
            }

            // Even spacing prevents overlapping KCC capsules from ejecting through the floor.
            // Reuse the positions the rune circles already marked when this wave telegraphed.
            var positions = this.pendingPositions != null && this.pendingPositions.Length == wave.Count
                ? this.pendingPositions
                : WaveSpawnLayout.BuildPositions(this.spawnPoints, wave.Count);
            var absoluteWave = this.state.AbsoluteWaveIndex;
            Debug.Log(
                $"[RoomWaveDirector] {this.roomId} spawning wave {absoluteWave + 1}" +
                (this.endlessMode ? $" (loop {this.state.LoopsCompleted + 1})" : $"/{this.waves.Length}") +
                $" count={wave.Count}",
                this);

            var activeCoordinator = this.squadCoordinator;
            if (activeCoordinator == null && positions.Length > 1)
            {
                activeCoordinator = this.GetComponent<SquadCoordinator>()
                    ?? this.gameObject.AddComponent<SquadCoordinator>();
                this.squadCoordinator = activeCoordinator;
            }

            for (var i = 0; i < positions.Length; i++)
            {
                var rotation = this.spawnPoints[i % this.spawnPoints.Length].rotation;
                var instance = Instantiate(this.enemyPrefab, positions[i], rotation);
                instance.name = $"{this.enemyPrefab.name}_W{absoluteWave}_{i}";

                // Additive chain unloads rooms by scene — keep spawns in the director scene
                // so Horde enemies do not leak into Gameplay/active and survive unload.
                if (instance.scene != this.gameObject.scene)
                {
                    SceneManager.MoveGameObjectToScene(instance, this.gameObject.scene);
                }

                SyncSpawnedMotor(instance, positions[i], rotation);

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

                if (activeCoordinator != null && instance.TryGetComponent<SquadMemberSensor>(out var squadMember))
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

            this.pendingPositions = WaveSpawnLayout.BuildPositions(this.spawnPoints, wave.Count);
            if (this.pendingPositions.Length == 0)
            {
                return;
            }

            var coverRadius = SpawnTelegraphTiming.MeasureCoverRadius(this.enemyPrefab);
            this.EnsureView().Begin(
                this.pendingPositions,
                coverRadius,
                SpawnTelegraphTiming.CircleDiameter,
                SpawnTelegraphTiming.PillarHeight);
            this.telegraphView.SetGrowth(this.state.PreSpawnProgress);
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
            this.pendingPositions = null;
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
