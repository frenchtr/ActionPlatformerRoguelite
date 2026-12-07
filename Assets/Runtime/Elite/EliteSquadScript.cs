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
            this.state = new EliteEncounterState();
            var spawned = 0;
            spawned += this.SpawnElite();
            spawned += this.SpawnEscorts();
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

        private int SpawnElite()
        {
            var prefab = this.host.ElitePrefab;
            var spawn = this.host.EliteSpawnPoint;
            if (prefab == null || spawn == null)
            {
                Debug.LogError($"[EliteEncounterDirector] {this.host.RoomId} missing elite prefab or spawn", this.host);
                return 0;
            }

            var instance = UnityEngine.Object.Instantiate(prefab, spawn.position, spawn.rotation);
            EncounterStatScaler.ApplyTo(instance);
            instance.name = $"{prefab.name}_Elite";
            this.InjectPlayerIntoElite(instance);
            instance.SetActive(true);
            this.MoveSpawnToDirectorScene(instance);
            SyncSpawnedMotor(instance, spawn.position, spawn.rotation);
            return this.RegisterAlive(instance);
        }

        private void InjectPlayerIntoElite(GameObject eliteInstance)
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
            var targetContext = eliteInstance.GetComponent<IPlayerTargetContext>();
            targetContext?.SetPlayerTarget(playerRoot);
        }

        private int SpawnEscorts()
        {
            var prefab = this.host.EscortPrefab;
            if (prefab == null)
            {
                Debug.LogError($"[EliteEncounterDirector] {this.host.RoomId} missing escort prefab", this.host);
                return 0;
            }

            var points = this.host.EscortSpawnPoints;
            if (points == null || points.Length == 0)
            {
                Debug.LogError($"[EliteEncounterDirector] {this.host.RoomId} missing escort spawn points", this.host);
                return 0;
            }

            var spawned = 0;
            for (var i = 0; i < points.Length; i++)
            {
                var point = points[i];
                if (point == null)
                {
                    continue;
                }

                var instance = UnityEngine.Object.Instantiate(prefab, point.position, point.rotation);
                EncounterStatScaler.ApplyTo(instance);
                instance.name = $"{prefab.name}_Escort_{i}";
                instance.SetActive(true);
                this.MoveSpawnToDirectorScene(instance);
                SyncSpawnedMotor(instance, point.position, point.rotation);
                spawned += this.RegisterAlive(instance);
            }

            return spawned;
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
