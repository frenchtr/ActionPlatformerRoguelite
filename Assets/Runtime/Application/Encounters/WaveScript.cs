using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;
using UnityEngine.SceneManagement;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Encounters
{
    /// <summary>
    /// Horde wave content: state, spawn, motor sync, scene move, squad register, endless flag.
    /// Reads the director's serialized fields when a method runs.
    /// </summary>
    public sealed class WaveScript : IEncounterScript, IWaveProgressSource
    {
        private readonly RoomWaveDirector host;
        private EncounterClearTracker tracker;
        private SpawnTelegraphView telegraphView;
        private WaveSpawnLayout.SpawnPose[] pendingPoses;
        private System.Random random;
        private bool telegraphShown;
        private bool releasing;
        private WaveDefinition releasingWave;
        private int spawnedThisRelease;
        private readonly EncounterArrival arrival = new EncounterArrival();

        public WaveScript(RoomWaveDirector host)
        {
            this.host = host;
        }

        public void AttachTracker(EncounterClearTracker clearTracker)
        {
            this.tracker = clearTracker;
        }

        public bool IsCleared
        {
            get
            {
                var state = this.host.WaveState;
                return state != null && state.IsCleared;
            }
        }

        public bool SuppressClearPublish => this.host.EndlessMode;

        public bool TryCopyWaveProgress(out WaveProgress progress)
        {
            var state = this.host.WaveState;
            if (state == null)
            {
                progress = default;
                return false;
            }

            progress = state.CopyProgress();
            return true;
        }

        public void OnSessionArmed()
        {
            this.arrival.TryEngageOnArm(this.host.WaitsForRoomEnter, this.host.IsPlayerInsideRoom);
            this.BeginWaves();
        }

        public void Tick(float deltaTime)
        {
            this.TryReleaseArrivalFromPresence();

            var state = this.host.WaveState;
            if (state == null || state.IsCleared)
            {
                return;
            }

            this.EnsureTelegraphShown();
            state.Tick(deltaTime);
            if (this.telegraphShown && this.telegraphView != null)
            {
                this.telegraphView.Advance(deltaTime);
            }

            if (state.TryConsumeSpawn(out var wave))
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
        }

        public void OnCombatantDied()
        {
            var state = this.host.WaveState;
            if (state == null)
            {
                return;
            }

            state.NotifyEnemyDied();
            this.ReleaseSpawnTelegraphs();
            Debug.Log(
                $"[RoomWaveDirector] {this.host.RoomId} enemy died; alive={state.AliveCount} wave={state.WaveIndex} waitingSpawn={state.IsWaitingToSpawn} cleared={state.IsCleared}",
                this.host);
        }

        public void OnPlayerEnteredRoom()
        {
            this.TryReleaseArrivalFromPresence(forceEnterEvent: true);
        }

        /// <summary>
        /// Dense kitbash Enter volumes can miss <see cref="Trigger.Entered"/> when the
        /// overlap buffer truncates. Presence polling uses <see cref="Room.IsPlayerInside"/>
        /// so AI still arms once the player is in the arena with the wave.
        /// </summary>
        private void TryReleaseArrivalFromPresence(bool forceEnterEvent = false)
        {
            if (!this.arrival.IsWaiting)
            {
                return;
            }

            if (!forceEnterEvent && !this.host.IsPlayerInsideRoom)
            {
                return;
            }

            if (!this.arrival.TryEngageOnEnter())
            {
                return;
            }

            this.arrival.Release();
        }

        private void BeginWaves()
        {
            this.ClearTelegraph();
            this.host.BuildSchedule();
            var waveCount = this.host.WaveCount;
            if (waveCount <= 0)
            {
                Debug.LogError($"[RoomWaveDirector] {this.host.RoomId} missing formation", this.host);
                return;
            }

            var telegraphSeconds = this.host.WaveTelegraphSeconds;
            var state = new WaveEncounterState(
                waveCount,
                this.host.PlanWave,
                telegraphSeconds,
                this.host.EndlessMode,
                skipOpeningWaveDelay: telegraphSeconds > 0f);
            state.Start();
            this.host.WaveState = state;
            Debug.Log(
                $"[RoomWaveDirector] {this.host.RoomId} encounter started ({waveCount} waves, endless={this.host.EndlessMode})",
                this.host);
        }

        public void SpawnWave(WaveDefinition wave)
        {
            if (!this.CanSpawn())
            {
                this.host.WaveState?.ForgetUnspawned(wave.Count);
                Debug.LogError($"[RoomWaveDirector] {this.host.RoomId} missing prefab or spawn points", this.host);
                return;
            }

            var poses = this.SelectPoses(wave.Count);
            this.Remember(poses);
            if (poses.Length == 0)
            {
                this.host.WaveState?.ForgetUnspawned(wave.Count);
                Debug.LogError($"[RoomWaveDirector] {this.host.RoomId} missing prefab or spawn points", this.host);
                return;
            }

            this.ReconcileSpawnedCount(wave, poses.Length);
            this.LogWave(poses.Length);
            for (var i = 0; i < poses.Length; i++)
            {
                this.SpawnOne(wave, i, poses[i]);
            }
        }

        public int DebugKillEnemies()
        {
            var killed = 0;
            var killables = UnityEngine.Object.FindObjectsByType<KillableBehaviour>(FindObjectsSortMode.None);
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

        public string DebugSkipWave()
        {
            var state = this.host.WaveState;
            if (state == null || state.IsCleared)
            {
                return $"{this.host.RoomId}: no active wave to skip.";
            }

            var removed = this.DestroyEnemiesSilent();
            this.tracker?.ClearAlive();
            this.ClearTelegraph(dropUnreleased: false);
            state.ForceAdvanceWave();
            return $"{this.host.RoomId}: skipped wave (removed={removed}, waveIndex={state.WaveIndex}, cleared={state.IsCleared}).";
        }

        /// <summary>
        /// Removes living enemies without death signals and ends the wave state, including endless mode.
        /// </summary>
        public int DebugForceClear()
        {
            var removed = this.DestroyEnemiesSilent();
            this.tracker?.ClearAlive();
            this.ClearTelegraph(dropUnreleased: false);
            this.host.WaveState?.ForceClear();
            return removed;
        }

        public void ClearTelegraph(bool dropUnreleased = true)
        {
            if (dropUnreleased)
            {
                this.ForgetUnreleasedSpawns();
            }
            this.telegraphView?.Clear();
            this.telegraphShown = false;
            this.releasing = false;
            this.spawnedThisRelease = 0;
            this.pendingPoses = null;
        }

        private void ForgetUnreleasedSpawns()
        {
            var state = this.host.WaveState;
            if (!this.releasing || state == null || state.IsCleared)
            {
                return;
            }

            // Nothing has spawned yet, so the living count is still the planned wave,
            // which can be larger than the poses that were about to appear.
            if (this.spawnedThisRelease == 0)
            {
                state.ForgetUnspawned(state.AliveCount);
                return;
            }

            var planned = this.pendingPoses != null ? this.pendingPoses.Length : state.AliveCount;
            var unspawned = planned - this.spawnedThisRelease;
            if (unspawned > 0)
            {
                state.ForgetUnspawned(unspawned);
            }
        }

        private int DestroyEnemiesSilent()
        {
            var removed = 0;
            var killables = UnityEngine.Object.FindObjectsByType<KillableBehaviour>(FindObjectsSortMode.None);
            for (var i = 0; i < killables.Length; i++)
            {
                var killable = killables[i];
                if (!this.IsDirectorSceneEnemy(killable))
                {
                    continue;
                }

                UnityEngine.Object.Destroy(killable.gameObject);
                removed++;
            }

            return removed;
        }

        private bool IsDirectorSceneEnemy(KillableBehaviour killable)
        {
            if (killable == null || killable.gameObject.scene != this.host.gameObject.scene)
            {
                return false;
            }

            return killable.GetComponentInParent<PlayerCharacter>() == null;
        }

        private void SpawnReady(WaveDefinition wave)
        {
            if (this.telegraphView == null || !this.CanSpawn())
            {
                this.ForgetUnreleasedSpawns();
                this.releasing = false;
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

                var spawned = this.SpawnOne(wave, index, pose);
                this.telegraphView.BeginFade(index, SpawnTelegraphTiming.FadeSeconds, deferTick: true);
                this.telegraphView.BindCombatant(index, spawned);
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
            var points = this.host.WaveSpawnPoints;
            if (points == null || points.Length == 0)
            {
                Debug.LogError($"[RoomWaveDirector] {this.host.RoomId} missing prefab or spawn points", this.host);
                return false;
            }

            return true;
        }

        private void LogWave(int spawned)
        {
            var state = this.host.WaveState;
            var absoluteWave = state.AbsoluteWaveIndex;
            var waveCount = this.host.WaveCount;
            Debug.Log(
                $"[RoomWaveDirector] {this.host.RoomId} spawning wave {absoluteWave + 1}" +
                (this.host.EndlessMode ? $" (loop {state.LoopsCompleted + 1})" : $"/{waveCount}") +
                $" count={spawned}",
                this.host);
        }

        private void Remember(WaveSpawnLayout.SpawnPose[] poses)
        {
            if (poses == null || poses.Length == 0)
            {
                this.host.RememberChosenPoints(null);
                return;
            }

            var positions = new Vector3[poses.Length];
            for (var i = 0; i < poses.Length; i++)
            {
                positions[i] = poses[i].Position;
            }

            this.host.RememberChosenPoints(positions);
        }

        private WaveSpawnLayout.SpawnPose[] SelectPoses(int count)
        {
            this.random ??= new System.Random();
            return WaveSpawnLayout.Select(this.host.WaveSpawnPoints, count, this.random);
        }

        private WaveSpawnLayout.SpawnPose PoseAt(int index)
        {
            if (this.pendingPoses != null && index >= 0 && index < this.pendingPoses.Length)
            {
                return this.pendingPoses[index];
            }

            var points = this.host.WaveSpawnPoints;
            var point = points[index % points.Length];
            var position = point.position;
            position.y += WaveSpawnLayout.DefaultSpawnLift;
            return new WaveSpawnLayout.SpawnPose(position, point.rotation);
        }

        private void ReconcileSpawnedCount(WaveDefinition wave, int spawned)
        {
            var state = this.host.WaveState;
            if (state == null || spawned <= 0 || spawned >= wave.Count)
            {
                return;
            }

            Debug.Log(
                $"[RoomWaveDirector] {this.host.RoomId} wave asked for {wave.Count} enemies. Spawning {spawned} so at most {WaveSpawnLayout.MaxUsePercent}% of the spawn points are used.",
                this.host);
            state.NoteSpawned(spawned);
        }

        private void ReleaseSpawnTelegraphs()
        {
            this.telegraphView?.DismissDeadCombatants();
            if (this.host.WaveState != null && this.host.WaveState.IsCleared)
            {
                // A cleared fight stops ticking, so a pillar still fading would stay in the room.
                this.ClearTelegraph(dropUnreleased: false);
            }
        }

        private GameObject SpawnOne(WaveDefinition wave, int index, WaveSpawnLayout.SpawnPose pose)
        {
            var prefab = PrefabAt(wave, index);
            if (prefab == null)
            {
                Debug.LogError($"[RoomWaveDirector] {this.host.RoomId} missing prefab or spawn points", this.host);
                return null;
            }

            var position = pose.Position;
            var rotation = pose.Rotation;
            var instance = UnityEngine.Object.Instantiate(prefab, position, rotation);
            this.host.SpendSpawn(prefab);
            EncounterThreatAdapter.ApplySpawn(instance, this.host.GetComponentInParent<EncounterThreatAdapter>());
            var absoluteWave = this.host.WaveState.AbsoluteWaveIndex;
            instance.name = $"{prefab.name}_W{absoluteWave}_{index}";

            if (instance.scene != this.host.gameObject.scene)
            {
                SceneManager.MoveGameObjectToScene(instance, this.host.gameObject.scene);
            }

            SyncSpawnedMotor(instance, position, rotation);

            if (instance.TryGetComponent<HealthBehaviour>(out var healthBehaviour))
            {
                this.tracker?.Register(healthBehaviour.GetEntityId());
            }
            else
            {
                Debug.LogError(
                    $"[RoomWaveDirector] {instance.name} spawned without HealthBehaviour — wave clear will stall",
                    instance);
            }

            var playerRoot = this.host.WavePlayerService?.Player?.Root;
            if (playerRoot != null && instance.TryGetComponent<IPlayerTargetContext>(out var targetContext))
            {
                targetContext.SetPlayerTarget(playerRoot);
            }

            if (wave.Count > 1)
            {
                var activeCoordinator = this.host.WaveSquad;
                if (activeCoordinator == null)
                {
                    activeCoordinator = this.host.GetComponent<SquadCoordinator>()
                        ?? this.host.gameObject.AddComponent<SquadCoordinator>();
                    this.host.WaveSquad = activeCoordinator;
                }

                if (instance.TryGetComponent<SquadMemberSensor>(out var squadMember))
                {
                    activeCoordinator.Register(squadMember);
                }
            }

            this.arrival.NoteSpawned(instance);
            return instance;
        }

        private void EnsureTelegraphShown()
        {
            var state = this.host.WaveState;
            var telegraphSeconds = this.host.WaveTelegraphSeconds;
            if (this.telegraphShown
                || state == null
                || !state.IsWaitingToSpawn
                || telegraphSeconds <= 0f)
            {
                return;
            }

            if (!state.TryPeekPendingWave(out var wave))
            {
                return;
            }

            this.pendingPoses = this.SelectPoses(wave.Count);
            this.Remember(this.pendingPoses);
            if (this.pendingPoses.Length == 0)
            {
                return;
            }

            var positions = new Vector3[this.pendingPoses.Length];
            for (var i = 0; i < this.pendingPoses.Length; i++)
            {
                positions[i] = this.pendingPoses[i].Position;
            }

            var coverRadius = CoverRadius(wave);
            this.spawnedThisRelease = 0;
            this.releasing = false;
            this.EnsureView().Begin(
                positions,
                coverRadius,
                SpawnTelegraphTiming.CircleDiameter,
                SpawnTelegraphTiming.PillarHeight,
                telegraphSeconds,
                SpawnTelegraphTiming.StaggerSeconds,
                CoverRadii(wave, positions.Length));
            this.telegraphShown = true;
        }

        private static GameObject PrefabAt(WaveDefinition wave, int index)
        {
            if (wave.Prefabs == null || index < 0 || index >= wave.Prefabs.Length)
            {
                return null;
            }

            return wave.Prefabs[index];
        }

        private static float CoverRadius(WaveDefinition wave)
        {
            var radii = CoverRadii(wave, wave.Prefabs != null ? wave.Prefabs.Length : 0);
            var radius = SpawnTelegraphTiming.MinimumCoverRadius;
            for (var i = 0; i < radii.Length; i++)
            {
                radius = Mathf.Max(radius, radii[i]);
            }

            return radius;
        }

        private static float[] CoverRadii(WaveDefinition wave, int count)
        {
            if (count <= 0)
            {
                return System.Array.Empty<float>();
            }

            var radii = new float[count];
            for (var i = 0; i < count; i++)
            {
                radii[i] = SpawnTelegraphTiming.MeasureCoverRadius(PrefabAt(wave, i));
            }

            return radii;
        }

        private SpawnTelegraphView EnsureView()
        {
            if (this.telegraphView != null)
            {
                return this.telegraphView;
            }

            var viewObject = new GameObject("SpawnTelegraph");
            viewObject.transform.SetParent(this.host.transform, false);
            this.telegraphView = viewObject.AddComponent<SpawnTelegraphView>();
            return this.telegraphView;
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
