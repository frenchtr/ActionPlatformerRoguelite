using System.Collections;
using System.Collections.Generic;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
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

        private ISignalBus Bus => this.signalBus != null
            ? this.signalBus
            : (GameplaySceneContext.TryGet(out var ctx) ? ctx.SignalBus : null);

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
                this.room = this.GetComponentInParent<RoomModule>(true) ?? this.FindRoomInSameScene();
            }

            this.SyncRoomIdFromIdentity();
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
            Debug.Log(
                $"[RoomWaveDirector] {this.roomId} encounter started ({this.waves.Length} waves, endless={this.endlessMode})",
                this);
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
                // so Horde enemies do not leak into Gameplay/active and survive unload.
                if (instance.scene != this.gameObject.scene)
                {
                    SceneManager.MoveGameObjectToScene(instance, this.gameObject.scene);
                }

                SyncSpawnedMotor(instance, positions[i], rotation);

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
