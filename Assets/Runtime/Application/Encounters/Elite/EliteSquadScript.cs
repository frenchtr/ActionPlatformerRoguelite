using System;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite
{
    /// <summary>
    /// Elite squad content: spawn, motor sync, scene move, and the shared wave clock.
    /// Later waves open the same spawn portal as a horde. Each marker is sized to the
    /// enemy that comes out of it, so an elite portal is wider than an escort's.
    /// The opening wave is already in the room.
    /// </summary>
    public sealed class EliteSquadScript : IEncounterScript, IWaveProgressSource
    {
        private readonly EliteEncounterDirector host;
        private EncounterClearTracker tracker;
        private WaveEncounterState state;
        private SpawnTelegraphView telegraphView;
        private WaveSpawnLayout.SpawnPose[] pendingPoses;
        private bool telegraphShown;
        private bool releasing;
        private WaveDefinition releasingWave;
        private int spawnedThisRelease;
        private bool blocked;
        private readonly EncounterArrival arrival = new EncounterArrival();

        public EliteSquadScript(EliteEncounterDirector host)
        {
            this.host = host;
        }

        public void AttachTracker(EncounterClearTracker clearTracker)
        {
            this.tracker = clearTracker;
        }

        public int AliveCount => this.state?.AliveCount ?? 0;

        public bool IsCleared => this.blocked || (this.state != null && this.state.IsCleared);

        public bool TryCopyWaveProgress(out WaveProgress progress)
        {
            if (this.state == null)
            {
                progress = default;
                return false;
            }

            progress = this.state.CopyProgress();
            return true;
        }

        public bool IsWaitingToSpawn => this.state != null && this.state.IsWaitingToSpawn;

        public float PreSpawnProgress => this.state != null ? this.state.PreSpawnProgress : 0f;

        public bool SuppressClearPublish => false;

        internal WaveEncounterState WaveState => this.state;

        public void OnSessionArmed()
        {
            this.arrival.TryEngageOnArm(this.host.WaitsForRoomEnter, this.host.IsPlayerInsideRoom);
            this.BeginWaves();
        }

        public void Tick(float deltaTime)
        {
            this.TryReleaseArrivalFromPresence();

            if (this.blocked || this.state == null || this.state.IsCleared)
            {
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
        }

        public void OnCombatantDied()
        {
            if (this.state == null)
            {
                return;
            }

            this.state.NotifyEnemyDied();
            this.ReleaseSpawnTelegraphs();
            Debug.Log(
                $"[EliteEncounterDirector] {this.host.RoomId} target died; alive={this.state.AliveCount} wave={this.state.WaveIndex} cleared={this.state.IsCleared}",
                this.host);
        }

        public void OnPlayerEnteredRoom()
        {
            this.TryReleaseArrivalFromPresence(forceEnterEvent: true);
        }

        /// <summary>
        /// Dense kitbash Enter volumes can miss Trigger.Entered. Presence polling uses the
        /// room overlap so AI still arms once the player is inside.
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
            this.blocked = false;
            this.host.BuildSchedule();
            if (!this.HasSpawnLayout())
            {
                this.host.RememberPlan(0, null, 0, 0, null, null);
                Debug.LogError(
                    $"[EliteEncounterDirector] {this.host.RoomId} missing spawn table or spawn points",
                    this.host);
                this.blocked = true;
                return;
            }

            var waveCount = this.host.WaveCount;
            if (waveCount <= 0)
            {
                Debug.LogError(
                    $"[EliteEncounterDirector] {this.host.RoomId} missing formation",
                    this.host);
                this.blocked = true;
                return;
            }

            var telegraphSeconds = this.host.TelegraphSeconds;
            this.state = new WaveEncounterState(
                waveCount,
                this.PlanWave,
                telegraphSeconds,
                endless: false,
                skipOpeningWaveDelay: telegraphSeconds > 0f);
            this.state.Start();
            Debug.Log(
                $"[EliteEncounterDirector] {this.host.RoomId} encounter started (alive={this.state.AliveCount}, waves={waveCount})",
                this.host);
        }

        /// <summary>
        /// Removes living enemies without death signals and ends the wave state.
        /// </summary>
        public int DebugForceClear()
        {
            var removed = this.DestroyEnemiesSilent();
            this.tracker?.ClearAlive();
            this.ClearTelegraph(dropUnreleased: false);
            this.state?.ForceClear();
            return removed;
        }

        internal void ClearTelegraph(bool dropUnreleased = true)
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
            if (!this.releasing || this.state == null || this.state.IsCleared)
            {
                return;
            }

            if (this.spawnedThisRelease == 0)
            {
                this.state.ForgetUnspawned(this.state.AliveCount);
                return;
            }

            var planned = this.pendingPoses != null ? this.pendingPoses.Length : this.state.AliveCount;
            var unspawned = planned - this.spawnedThisRelease;
            if (unspawned > 0)
            {
                this.state.ForgetUnspawned(unspawned);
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

        private WaveDefinition PlanWave(int waveIndex)
        {
            var schedule = this.host.Schedule;
            if (schedule == null || waveIndex < 0 || waveIndex >= schedule.Length)
            {
                return new WaveDefinition
                {
                    Count = 0,
                    Prefabs = Array.Empty<GameObject>(),
                };
            }

            var wave = schedule[waveIndex];
            var prefabs = wave.Prefabs ?? Array.Empty<GameObject>();
            return new WaveDefinition
            {
                Count = prefabs.Length,
                Prefabs = prefabs,
            };
        }

        private void SpawnWave(WaveDefinition wave)
        {
            if (!this.HasSpawnLayout())
            {
                this.state?.ForgetUnspawned(wave.Count);
                return;
            }

            var poses = this.SelectPoses(wave.Count);
            this.Remember(poses);
            if (poses.Length == 0)
            {
                this.state?.ForgetUnspawned(wave.Count);
                return;
            }

            this.ReconcileSpawnedCount(wave, poses.Length);
            for (var i = 0; i < poses.Length; i++)
            {
                this.SpawnOne(PrefabAt(wave, i), i, poses[i]);
            }
        }

        private void SpawnReady(WaveDefinition wave)
        {
            if (this.telegraphView == null || !this.HasSpawnLayout())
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
            }

            for (var i = 0; i < indices.Length; i++)
            {
                var index = indices[i];
                var pose = this.PoseAt(index);
                if (this.telegraphView.TryCopyPosition(index, out var marked))
                {
                    pose = new WaveSpawnLayout.SpawnPose(marked, pose.Rotation);
                }

                var spawned = this.SpawnOne(PrefabAt(wave, index), index, pose);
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

        private void EnsureTelegraphShown()
        {
            var telegraphSeconds = this.host.TelegraphSeconds;
            if (this.telegraphShown
                || this.state == null
                || !this.state.IsWaitingToSpawn
                || telegraphSeconds <= 0f)
            {
                return;
            }

            if (!this.state.TryPeekPendingWave(out var wave))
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
            var radii = new float[this.pendingPoses.Length];
            var cover = SpawnTelegraphTiming.MinimumCoverRadius;
            for (var i = 0; i < this.pendingPoses.Length; i++)
            {
                positions[i] = this.pendingPoses[i].Position;
                radii[i] = SpawnTelegraphTiming.MeasureCoverRadius(PrefabAt(wave, i));
                cover = Mathf.Max(cover, radii[i]);
            }

            this.spawnedThisRelease = 0;
            this.releasing = false;
            this.EnsureView().Begin(
                positions,
                cover,
                SpawnTelegraphTiming.CircleDiameter,
                SpawnTelegraphTiming.PillarHeight,
                telegraphSeconds,
                SpawnTelegraphTiming.StaggerSeconds,
                radii);
            this.telegraphShown = true;
        }

        private bool HasSpawnLayout()
        {
            var points = this.host.SpawnPoints;
            return this.host.SpawnTable != null && points != null && points.Length > 0;
        }

        private void Remember(WaveSpawnLayout.SpawnPose[] poses)
        {
            var index = this.state != null ? this.state.WaveIndex : 0;
            var schedule = this.host.Schedule;
            var share = 0;
            string formationName = null;
            GameObject[] prefabs = null;
            if (schedule != null && index >= 0 && index < schedule.Length)
            {
                share = schedule[index].Share;
                formationName = schedule[index].FormationName;
                prefabs = schedule[index].Prefabs;
            }

            var pointCount = this.host.SpawnPoints != null ? this.host.SpawnPoints.Length : 0;
            var cap = WaveSpawnLayout.ResolveCount(int.MaxValue, pointCount);
            if (poses == null || poses.Length == 0)
            {
                this.host.RememberPlan(index, prefabs, share, cap, formationName, null);
                return;
            }

            var chosen = new Vector3[poses.Length];
            for (var i = 0; i < poses.Length; i++)
            {
                chosen[i] = poses[i].Position;
            }

            this.host.RememberPlan(index, prefabs, share, cap, formationName, chosen);
        }

        private WaveSpawnLayout.SpawnPose[] SelectPoses(int count)
        {
            return WaveSpawnLayout.Select(this.host.SpawnPoints, count, this.host.Random);
        }

        private WaveSpawnLayout.SpawnPose PoseAt(int index)
        {
            if (this.pendingPoses != null && index >= 0 && index < this.pendingPoses.Length)
            {
                return this.pendingPoses[index];
            }

            var points = this.host.SpawnPoints;
            var point = points[index % points.Length];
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

            this.state.NoteSpawned(spawned);
        }

        private void ReleaseSpawnTelegraphs()
        {
            this.telegraphView?.DismissDeadCombatants();
            if (this.state != null && this.state.IsCleared)
            {
                // A cleared fight stops ticking, so a pillar still fading would stay in the room.
                this.ClearTelegraph(dropUnreleased: false);
            }
        }

        private GameObject SpawnOne(GameObject prefab, int index, WaveSpawnLayout.SpawnPose pose)
        {
            if (prefab == null)
            {
                Debug.LogError(
                    $"[EliteEncounterDirector] {this.host.RoomId} missing spawn table or spawn points",
                    this.host);
                return null;
            }

            var instance = UnityEngine.Object.Instantiate(prefab, pose.Position, pose.Rotation);
            this.host.SpendSpawn(prefab);
            EncounterThreatAdapter.ApplySpawn(instance, this.host.GetComponentInParent<EncounterThreatAdapter>());
            var waveIndex = this.state != null ? this.state.WaveIndex : 0;
            instance.name = $"{prefab.name}_W{waveIndex}_{index}";
            this.InjectPlayer(instance);
            instance.SetActive(true);
            this.MoveSpawnToDirectorScene(instance);
            SyncSpawnedMotor(instance, pose.Position, pose.Rotation);
            this.arrival.NoteSpawned(instance);
            this.RegisterAlive(instance);
            return instance;
        }

        private static GameObject PrefabAt(WaveDefinition wave, int index)
        {
            if (wave.Prefabs == null || index < 0 || index >= wave.Prefabs.Length)
            {
                return null;
            }

            return wave.Prefabs[index];
        }

        private void InjectPlayer(GameObject instance)
        {
            var playerRoot = this.host.Player;
            if (playerRoot == null)
            {
                playerRoot = this.host.PlayerService?.Player?.Root;
            }

            if (playerRoot == null)
            {
                return;
            }

            this.host.Player = playerRoot;
            if (instance.TryGetComponent<IPlayerTargetContext>(out var targetContext))
            {
                targetContext.SetPlayerTarget(playerRoot);
            }
        }

        private void MoveSpawnToDirectorScene(GameObject instance)
        {
            if (this.host.gameObject.scene.IsValid() && instance.scene != this.host.gameObject.scene)
            {
                SceneManager.MoveGameObjectToScene(instance, this.host.gameObject.scene);
            }
        }

        private int RegisterAlive(GameObject instance)
        {
            if (instance.TryGetComponent<HealthBehaviour>(out var healthBehaviour))
            {
                this.tracker?.Register(healthBehaviour.GetEntityId());
                return 1;
            }

            Debug.LogError(
                $"[EliteEncounterDirector] {instance.name} spawned without HealthBehaviour — clear will stall",
                instance);
            return 0;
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
