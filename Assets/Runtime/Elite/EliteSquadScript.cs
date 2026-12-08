using System;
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
            this.host.BuildSchedule();
            this.state = new EliteEncounterState();
            var spawned = this.SpawnWave(0);
            this.state.StartEncounter(this.host.WaveCount, spawned);
            this.SpawnUntilPresent();
            Debug.Log(
                $"[EliteEncounterDirector] {this.host.RoomId} encounter started (alive={this.state.AliveCount}, waves={this.host.WaveCount})",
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
            this.SpawnUntilPresent();
            Debug.Log(
                $"[EliteEncounterDirector] {this.host.RoomId} target died; alive={this.state.AliveCount} wave={this.state.WaveIndex} cleared={this.state.IsCleared}",
                this.host);
        }

        public void OnPlayerEnteredRoom()
        {
        }

        private void SpawnUntilPresent()
        {
            var guard = 0;
            while (this.state != null && this.state.AwaitingNextWave && guard < 32)
            {
                guard++;
                var spawned = this.SpawnWave(this.state.WaveIndex + 1);
                this.state.BeginNextWave(spawned);
            }
        }

        private int SpawnWave(int waveIndex)
        {
            var points = this.host.SpawnPoints;
            var table = this.host.SpawnTable;
            if (table == null || points == null || points.Length == 0)
            {
                this.host.RememberPlan(waveIndex, null, 0, 0, null, null);
                Debug.LogError(
                    $"[EliteEncounterDirector] {this.host.RoomId} missing spawn table or spawn points",
                    this.host);
                return 0;
            }

            var schedule = this.host.Schedule;
            if (schedule == null || waveIndex < 0 || waveIndex >= schedule.Length)
            {
                if (this.host.Formations == null || this.host.Formations.Length == 0)
                {
                    Debug.LogError(
                        $"[EliteEncounterDirector] {this.host.RoomId} missing formation",
                        this.host);
                }

                this.host.RememberPlan(waveIndex, null, 0, 0, null, null);
                return 0;
            }

            var wave = schedule[waveIndex];
            var prefabs = wave.Prefabs ?? Array.Empty<GameObject>();
            var cap = WaveSpawnLayout.ResolveCount(int.MaxValue, points.Length);
            if (prefabs.Length == 0)
            {
                this.host.RememberPlan(waveIndex, prefabs, wave.Share, cap, wave.FormationName, null);
                return 0;
            }

            var poses = WaveSpawnLayout.Select(points, prefabs.Length, this.host.Random);
            var chosen = new Vector3[poses.Length];
            for (var i = 0; i < poses.Length; i++)
            {
                chosen[i] = poses[i].Position;
            }

            this.host.RememberPlan(waveIndex, prefabs, wave.Share, cap, wave.FormationName, chosen);
            var spawned = 0;
            var count = poses.Length < prefabs.Length ? poses.Length : prefabs.Length;
            for (var i = 0; i < count; i++)
            {
                spawned += this.SpawnOne(prefabs[i], waveIndex, i, poses[i]);
            }

            return spawned;
        }

        private int SpawnOne(GameObject prefab, int waveIndex, int index, WaveSpawnLayout.SpawnPose pose)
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
            instance.name = $"{prefab.name}_W{waveIndex}_{index}";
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
