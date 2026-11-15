using System.Collections;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.SceneManagement;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Spawns finite waves of enemies in a room and publishes <see cref="RoomClearedSignal"/> when done.
    /// Prefetch may load Horde scenes early; when <see cref="beginOnRoomEnter"/> is set,
    /// waves only start after the player enters the room (same pattern as elite/boss arming).
    /// </summary>
    public class RoomWaveDirector : MonoBehaviour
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
        private bool startOnEnable = true;

        [SerializeField]
        private bool beginOnRoomEnter;

        [SerializeField]
        [Tooltip("When enabled, waves loop forever and RoomCleared is never published (testing).")]
        private bool endlessMode;

        private WaveEncounterState state;
        private readonly HashSet<EntityId> aliveEntityIds = new();
        private bool publishedCleared;
        private bool hasBegun;

        private ISignalBus Bus => this.signalBus;

        public string RoomId => this.roomId;

        public bool IsCleared => this.state != null && this.state.IsCleared;

        public bool EndlessMode => this.endlessMode;

        public int AliveCount => this.state?.AliveCount ?? 0;

        public int WaveIndex => this.state?.WaveIndex ?? -1;

        public bool HasBegun => this.hasBegun;

        private void Awake()
        {
            if (this.room == null)
            {
                this.room = this.GetComponentInParent<RoomModule>(true) ?? this.FindRoomInSameScene();
            }
        }

        private void OnEnable()
        {
            this.Bus?.Subscribe<DiedSignal>(this.OnDied);

            if (this.startOnEnable)
            {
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

            // Additive loads place the module at the origin before RoomSceneLoader snaps
            // it onto the chain. Checking IsPlayerInside that same frame false-triggers
            // against the Hub player — wait for align to settle first.
            yield return null;
            yield return null;

            if (!this.hasBegun && this.room != null && this.room.IsPlayerInside())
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
            if (this.hasBegun)
            {
                return;
            }

            this.hasBegun = true;
            this.aliveEntityIds.Clear();
            this.publishedCleared = false;
            this.state = new WaveEncounterState(this.waves, this.endlessMode);
            this.state.Start();
            // #region agent log
            try { var _run = Object.FindAnyObjectByType<TravisRFrench.ActionPlatformerRoguelite.Runtime.Run.RunController>(); var _idx = _run != null ? _run.CurrentChainIndex : -999; var _has5 = _run != null && _run.RoomLoader != null && _run.RoomLoader.TryGet(5, out _); var _p = GameObject.FindGameObjectWithTag("Player"); System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"H1\",\"location\":\"RoomWaveDirector.BeginEncounter\",\"message\":\"waves began\",\"data\":{\"roomId\":\"" + this.roomId + "\",\"scene\":\"" + this.gameObject.scene.name + "\",\"chainIndex\":" + _idx + ",\"hasGate5\":" + _has5.ToString().ToLower() + ",\"indexBehindHorde02\":" + (_idx < 4).ToString().ToLower() + ",\"playerPos\":\"" + (_p != null ? _p.transform.position.ToString("F2") : "n/a") + "\"},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion
            Debug.Log(
                $"[RoomWaveDirector] {this.roomId} encounter started ({this.waves.Length} waves, endless={this.endlessMode})",
                this);
        }

        private void OnRoomPlayerEntered(RoomModule entered)
        {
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
                // Additive chain unloads rooms by scene — keep spawns in the director scene
                // so Horde_01 enemies do not leak into Gameplay/active and survive unload.
                if (instance.scene != this.gameObject.scene)
                {
                    SceneManager.MoveGameObjectToScene(instance, this.gameObject.scene);
                }

                if (instance.TryGetComponent<HealthBehaviour>(out var healthBehaviour))
                {
                    this.aliveEntityIds.Add(healthBehaviour.GetEntityId());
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
            if (!this.aliveEntityIds.Remove(component.GetEntityId()))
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

        private RoomModule FindRoomInSameScene()
        {
            var scene = this.gameObject.scene;
            if (!scene.IsValid())
            {
                return null;
            }

            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                var candidate = roots[i].GetComponent<RoomModule>()
                    ?? roots[i].GetComponentInChildren<RoomModule>(true);
                if (candidate != null)
                {
                    return candidate;
                }
            }

            return null;
        }
    }
}
