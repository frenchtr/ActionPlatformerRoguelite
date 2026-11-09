using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Spawns finite waves of enemies in a room and publishes <see cref="RoomClearedSignal"/> when done.
    /// </summary>
    public class RoomWaveDirector : MonoBehaviour
    {
        [SerializeField]
        private string roomId = "FirstArena";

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
        private bool startOnEnable = true;

        [SerializeField]
        [Tooltip("When enabled, waves loop forever and RoomCleared is never published (testing).")]
        private bool endlessMode;

        private WaveEncounterState state;
        private readonly HashSet<int> aliveInstanceIds = new();
        private bool publishedCleared;

        private ISignalBus Bus => this.signalBus;

        public bool IsCleared => this.state != null && this.state.IsCleared;
        public bool EndlessMode => this.endlessMode;
        public int AliveCount => this.state?.AliveCount ?? 0;
        public int WaveIndex => this.state?.WaveIndex ?? -1;

        private void OnEnable()
        {
            this.Bus?.Subscribe<DiedSignal>(this.OnDied);
            if (this.startOnEnable)
            {
                this.BeginEncounter();
            }
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DiedSignal>(this.OnDied);
        }

        private void Update()
        {
            if (this.state == null || this.state.IsCleared)
            {
                this.PublishClearedIfNeeded();
                return;
            }

            this.state.Tick(Time.deltaTime);
            if (this.state.TryConsumeSpawn(out var wave))
            {
                this.SpawnWave(wave);
            }

            this.PublishClearedIfNeeded();
        }

        public void BeginEncounter()
        {
            this.aliveInstanceIds.Clear();
            this.publishedCleared = false;
            this.state = new WaveEncounterState(this.waves, this.endlessMode);
            this.state.Start();
            Debug.Log(
                $"[RoomWaveDirector] {this.roomId} encounter started ({this.waves.Length} waves, endless={this.endlessMode})",
                this);
        }

        private void SpawnWave(WaveDefinition wave)
        {
            if (this.enemyPrefab == null || this.spawnPoints == null || this.spawnPoints.Length == 0)
            {
                Debug.LogError($"[RoomWaveDirector] {this.roomId} missing prefab or spawn points", this);
                return;
            }

            // Even spacing prevents overlapping KCC capsules from ejecting through the floor.
            var positions = WaveSpawnLayout.BuildPositions(this.spawnPoints, wave.Count);
            var absoluteWave = this.state.AbsoluteWaveIndex;
            Debug.Log(
                $"[RoomWaveDirector] {this.roomId} spawning wave {absoluteWave + 1}" +
                (this.endlessMode ? $" (loop {this.state.LoopsCompleted + 1})" : $"/{this.waves.Length}") +
                $" count={wave.Count}",
                this);

            for (var i = 0; i < positions.Length; i++)
            {
                var rotation = this.spawnPoints[i % this.spawnPoints.Length].rotation;
                var instance = Instantiate(this.enemyPrefab, positions[i], rotation);
                instance.name = $"{this.enemyPrefab.name}_W{absoluteWave}_{i}";

                if (instance.TryGetComponent<HealthBehaviour>(out var healthBehaviour))
                {
                    this.aliveInstanceIds.Add((int)healthBehaviour.GetEntityId());
                }
                else
                {
                    Debug.LogError(
                        $"[RoomWaveDirector] {instance.name} spawned without HealthBehaviour — wave clear will stall",
                        instance);
                }
            }
        }

        private void OnDied(DiedSignal signal)
        {
            if (this.state == null || signal.Target is not Component component)
            {
                return;
            }

            // Entity IDs survive Unity fake-nulls better than hashing IHasHealth references.
            if (!this.aliveInstanceIds.Remove((int)component.GetEntityId()))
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
            if (this.endlessMode || this.publishedCleared || this.state == null || !this.state.IsCleared)
            {
                return;
            }

            this.publishedCleared = true;
            this.Bus?.Publish(new RoomClearedSignal { RoomId = this.roomId });
            Debug.Log($"[RoomWaveDirector] {this.roomId} CLEARED", this);
        }
    }
}
