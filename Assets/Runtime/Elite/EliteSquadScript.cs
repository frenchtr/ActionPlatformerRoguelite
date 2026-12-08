using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite
{
    /// <summary>
    /// Elite squad content: spawn, motor sync, scene move, and <see cref="EliteEncounterState"/>.
    /// Reads the director's serialized fields when a method runs.
    /// </summary>
    public sealed class EliteSquadScript : IEncounterScript
    {
        private readonly EliteEncounterDirector host;
        private EncounterClearTracker tracker;
        private EliteEncounterState state;

        public EliteSquadScript(EliteEncounterDirector host)
        {
            this.host = host;
        }

        public void AttachTracker(EncounterClearTracker clearTracker)
        {
            this.tracker = clearTracker;
        }

        public int AliveCount => this.state?.AliveCount ?? 0;

        public bool IsCleared => this.state != null && this.state.IsCleared;

        public bool SuppressClearPublish => false;

        public void OnSessionArmed()
        {
            this.host.MarkWaveOpened();
            this.state = new EliteEncounterState();
            var spawned = this.SpawnSquad();
            this.state.Start(spawned);
            Debug.Log(
                $"[EliteEncounterDirector] {this.host.RoomId} encounter started (alive={spawned})",
                this.host);
        }

        public void Tick(float deltaTime)
        {
        }

        public void OnCombatantDied()
        {
            if (this.state == null)
            {
                return;
            }

            this.state.NotifyTargetDied();
            Debug.Log(
                $"[EliteEncounterDirector] {this.host.RoomId} target died; alive={this.state.AliveCount} cleared={this.state.IsCleared}",
                this.host);
        }

        public void OnPlayerEnteredRoom()
        {
        }

        private int SpawnSquad()
        {
            var points = this.host.SpawnPoints;
            var table = this.host.SpawnTable;
            if (table == null || points == null || points.Length == 0)
            {
                this.host.RememberPlan(null, this.host.WaveBudget, 0, null);
                Debug.LogError(
                    $"[EliteEncounterDirector] {this.host.RoomId} missing spawn table or spawn points",
                    this.host);
                return 0;
            }

            var cap = WaveSpawnLayout.ResolveCount(int.MaxValue, points.Length);
            var prefabs = EncounterBudgetPlanner.Plan(
                table.Entries,
                this.host.WaveBudget,
                cap,
                this.host.Random,
                eliteRoom: true,
                isElite: EliteEncounterDirector.IsElitePrefab);
            if (prefabs.Length == 0)
            {
                this.host.RememberPlan(prefabs, this.host.WaveBudget, cap, null);
                return 0;
            }

            var poses = WaveSpawnLayout.Select(points, prefabs.Length, this.host.Random);
            var chosen = new Vector3[poses.Length];
            for (var i = 0; i < poses.Length; i++)
            {
                chosen[i] = poses[i].Position;
            }

            this.host.RememberPlan(prefabs, this.host.WaveBudget, cap, chosen);
            var spawned = 0;
            var count = poses.Length < prefabs.Length ? poses.Length : prefabs.Length;
            for (var i = 0; i < count; i++)
            {
                spawned += this.SpawnOne(prefabs[i], i, poses[i]);
            }

            return spawned;
        }

        private int SpawnOne(GameObject prefab, int index, WaveSpawnLayout.SpawnPose pose)
        {
            if (prefab == null)
            {
                Debug.LogError(
                    $"[EliteEncounterDirector] {this.host.RoomId} missing spawn table or spawn points",
                    this.host);
                return 0;
            }

            var instance = UnityEngine.Object.Instantiate(prefab, pose.Position, pose.Rotation);
            this.host.SpendSpawn(prefab);
            EncounterStatScaler.ApplyTo(instance);
            instance.name = $"{prefab.name}_{index}";
            this.InjectPlayer(instance);
            instance.SetActive(true);
            this.MoveSpawnToDirectorScene(instance);
            SyncSpawnedMotor(instance, pose.Position, pose.Rotation);
            return this.RegisterAlive(instance);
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
