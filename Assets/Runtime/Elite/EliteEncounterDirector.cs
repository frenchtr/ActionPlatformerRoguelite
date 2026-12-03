using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.SceneManagement;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite
{
    /// <summary>
    /// Spawns one elite and escorts, then publishes <see cref="RoomClearedSignal"/> when all die.
    /// Prefetch may load the Elite scene early. Stays <see cref="IDormantEncounter">dormant</see>
    /// until the run unlocks the room (preceding Gate) or <see cref="startOnEnable"/> begins immediately.
    /// </summary>
    public sealed class EliteEncounterDirector : MonoBehaviour, IDormantEncounter
    {
        public const string DefaultRoomId = "Elite";

        [SerializeField]
        private string roomId = DefaultRoomId;

        [SerializeField]
        private RoomModule room;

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
        private bool startOnEnable;

        [SerializeField]
        private bool beginOnRoomEnter = true;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        [Tooltip("Optional. When unset, taken from ScriptablePlayerService when the elite spawns.")]
        private Transform player;

        private EliteEncounterState state;
        private readonly EncounterClearTracker clearTracker = new();
        private bool hasBegun;

        private ISignalBus Bus => this.signalBus;

        public string RoomId => this.roomId;

        public bool IsCleared => this.state != null && this.state.IsCleared;

        public int AliveCount => this.state?.AliveCount ?? 0;

        public bool HasBegun => this.hasBegun;

        public bool IsDormant => !this.hasBegun;

        private void Awake()
        {
            if (this.room == null)
            {
                this.room = EncounterRoomResolver.Resolve(this);
            }

            this.clearTracker.Configure(this.Bus, this.roomId);
        }

        public void Wake()
        {
            this.BeginEncounter();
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

        private void Start()
        {
            if (this.hasBegun || this.startOnEnable || !this.beginOnRoomEnter)
            {
                return;
            }

            if (this.room != null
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

        private void OnRoomPlayerEntered(RoomModule entered)
        {
            if (this.room != null && !this.room.InhabitantsUnlocked)
            {
                return;
            }

            this.BeginEncounter();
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
            this.InjectPlayerIntoElite(instance);
            instance.SetActive(true);
            this.MoveSpawnToDirectorScene(instance);
            SyncSpawnedMotor(instance, this.eliteSpawnPoint.position, this.eliteSpawnPoint.rotation);
            return this.RegisterAlive(instance);
        }

        private void InjectPlayerIntoElite(GameObject eliteInstance)
        {
            var playerRoot = this.player;
            if (playerRoot == null)
            {
                playerRoot = this.playerService?.Player?.Root;
            }

            if (playerRoot == null)
            {
                return;
            }

            this.player = playerRoot;
            if (eliteInstance.TryGetComponent<BossController>(out var controller))
            {
                controller.SetPlayer(playerRoot);
            }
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
                this.MoveSpawnToDirectorScene(instance);
                SyncSpawnedMotor(instance, point.position, point.rotation);
                spawned += this.RegisterAlive(instance);
            }

            return spawned;
        }

        private void MoveSpawnToDirectorScene(GameObject instance)
        {
            if (this.gameObject.scene.IsValid() && instance.scene != this.gameObject.scene)
            {
                SceneManager.MoveGameObjectToScene(instance, this.gameObject.scene);
            }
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

        private int RegisterAlive(GameObject instance)
        {
            if (instance.TryGetComponent<HealthBehaviour>(out var healthBehaviour))
            {
                this.clearTracker.Register(healthBehaviour.GetEntityId());
                return 1;
            }

            Debug.LogError(
                $"[EliteEncounterDirector] {instance.name} spawned without HealthBehaviour — clear will stall",
                instance);
            return 0;
        }

        private void OnDied(DiedSignal signal)
        {
            if (this.state == null || !this.clearTracker.TryConsumeDeath(signal))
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
            if (!this.clearTracker.TryPublishCleared(isCleared: this.state != null && this.state.IsCleared))
            {
                return;
            }

            Debug.Log($"[EliteEncounterDirector] {this.roomId} CLEARED", this);
        }
    }
}
