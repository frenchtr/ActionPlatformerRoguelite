using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite
{
    /// <summary>
    /// Spawns one elite and escorts, then publishes <see cref="RoomClearedSignal"/> when all die.
    /// </summary>
    public sealed class EliteEncounterDirector : MonoBehaviour
    {
        public const string DefaultRoomId = "Elite";

        [SerializeField]
        private string roomId = DefaultRoomId;

        [SerializeField]
        private GameObject elitePrefab;

        [SerializeField]
        private Transform eliteSpawnPoint;

        [SerializeField]
        private GameObject escortPrefab;

        [SerializeField]
        private Transform[] escortSpawnPoints = System.Array.Empty<Transform>();

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private bool startOnEnable = true;

        private EliteEncounterState state;
        private readonly HashSet<int> aliveInstanceIds = new();
        private bool publishedCleared;

        private ISignalBus Bus => this.signalBus;

        public string RoomId => this.roomId;

        public bool IsCleared => this.state != null && this.state.IsCleared;

        public int AliveCount => this.state?.AliveCount ?? 0;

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
            this.PublishClearedIfNeeded();
        }

        public void BeginEncounter()
        {
            this.aliveInstanceIds.Clear();
            this.publishedCleared = false;
            this.state = new EliteEncounterState();

            var spawned = 0;
            spawned += this.SpawnElite();
            spawned += this.SpawnEscorts();

            this.state.Start(spawned);
            Debug.Log(
                $"[EliteEncounterDirector] {this.roomId} encounter started (alive={spawned})",
                this);
            this.PublishClearedIfNeeded();
        }

        private int SpawnElite()
        {
            if (this.elitePrefab == null || this.eliteSpawnPoint == null)
            {
                Debug.LogError($"[EliteEncounterDirector] {this.roomId} missing elite prefab or spawn", this);
                return 0;
            }

            var instance = Instantiate(
                this.elitePrefab,
                this.eliteSpawnPoint.position,
                this.eliteSpawnPoint.rotation);
            instance.name = $"{this.elitePrefab.name}_Elite";
            instance.SetActive(true);
            return this.RegisterAlive(instance);
        }

        private int SpawnEscorts()
        {
            if (this.escortPrefab == null)
            {
                Debug.LogError($"[EliteEncounterDirector] {this.roomId} missing escort prefab", this);
                return 0;
            }

            if (this.escortSpawnPoints == null || this.escortSpawnPoints.Length == 0)
            {
                Debug.LogError($"[EliteEncounterDirector] {this.roomId} missing escort spawn points", this);
                return 0;
            }

            var spawned = 0;
            for (var i = 0; i < this.escortSpawnPoints.Length; i++)
            {
                var point = this.escortSpawnPoints[i];
                if (point == null)
                {
                    continue;
                }

                var instance = Instantiate(this.escortPrefab, point.position, point.rotation);
                instance.name = $"{this.escortPrefab.name}_Escort_{i}";
                instance.SetActive(true);
                spawned += this.RegisterAlive(instance);
            }

            return spawned;
        }

        private int RegisterAlive(GameObject instance)
        {
            if (instance.TryGetComponent<HealthBehaviour>(out var healthBehaviour))
            {
                this.aliveInstanceIds.Add(healthBehaviour.GetInstanceID());
                return 1;
            }

            Debug.LogError(
                $"[EliteEncounterDirector] {instance.name} spawned without HealthBehaviour — clear will stall",
                instance);
            return 0;
        }

        private void OnDied(DiedSignal signal)
        {
            if (this.state == null || signal.Target is not Component component)
            {
                return;
            }

            if (!this.aliveInstanceIds.Remove(component.GetInstanceID()))
            {
                return;
            }

            this.state.NotifyTargetDied();
            Debug.Log(
                $"[EliteEncounterDirector] {this.roomId} target died; alive={this.state.AliveCount} cleared={this.state.IsCleared}",
                this);
            this.PublishClearedIfNeeded();
        }

        private void PublishClearedIfNeeded()
        {
            if (this.publishedCleared || this.state == null || !this.state.IsCleared)
            {
                return;
            }

            this.publishedCleared = true;
            this.Bus?.Publish(new RoomClearedSignal { RoomId = this.roomId });
            Debug.Log($"[EliteEncounterDirector] {this.roomId} CLEARED", this);
        }
    }
}
