using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.Signals;
using Unity.Behavior;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Keeps boss combat dormant until the run unlocks the boss room (preceding Gate)
    /// or the player enters an already-unlocked room. Prefetch can load Boss early;
    /// without this the Behavior graph would fight off-screen.
    /// Publishes <see cref="BossEncounterStartedSignal"/> once the boss is armed and the player is in the room.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class BossEncounterActivator : MonoBehaviour, IDormantEncounter
    {
        [SerializeField]
        private RoomModule room;

        [SerializeField]
        private Behaviour[] combatBehaviours;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        [Tooltip("Optional. When unset, taken from ScriptablePlayerService at arm time.")]
        private Transform player;

        private readonly BossEncounterState encounterState = new();
        private readonly EncounterClearTracker clearTracker = new();
        private bool armed;
        private bool clearTrackingStarted;

        private ISignalBus Bus => this.signalBus;

        public bool IsArmed => this.armed;

        public bool IsDormant => !this.armed;

        private void Awake()
        {
            this.ResolveReferences();
            this.ConfigureClearTracker();

            if (this.room == null)
            {
                Debug.LogWarning(
                    "[BossEncounterActivator] No Room found in scene — arming immediately so the boss is not permanently dormant.",
                    this);
                this.Arm();
                return;
            }

            this.SetCombatEnabled(false);
        }

        public void Wake()
        {
            this.Arm();
        }

        private void OnEnable()
        {
            this.Bus?.Subscribe<DiedSignal>(this.OnDied);
            if (this.room != null)
            {
                this.room.PlayerEntered += this.OnRoomPlayerEntered;
            }
        }

        private void Start()
        {
            if (!this.armed
                && this.room != null
                && this.room.InhabitantsUnlocked
                && this.room.IsPlayerInside())
            {
                this.Arm();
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

        /// <summary>
        /// Enables boss combat. Safe to call more than once.
        /// </summary>
        public void Arm()
        {
            if (this.armed)
            {
                return;
            }

            this.armed = true;
            this.InjectPlayerIntoTargetContext();
            this.SetCombatEnabled(true);
            this.GetComponent<PlayerTargetSensor>()?.Refresh();
            this.GetComponent<ArenaBoundsSensor>()?.RefreshArena();
            Debug.Log("[BossEncounterActivator] Boss armed — inhabitants unlocked / player entered", this);

            this.BeginClearTracking();
            this.PublishIfStarted(this.encounterState.NotifyArmed());
            if (this.room == null || this.room.IsPlayerInside())
            {
                this.PublishIfStarted(this.encounterState.NotifyPlayerEntered());
            }
        }

        private void PublishIfStarted(bool started)
        {
            if (!started)
            {
                return;
            }

            var boss = this.GetComponent<HealthBehaviour>();
            if (this.Bus == null || boss == null)
            {
                Debug.LogWarning("[BossEncounterActivator] Encounter started but no signal bus or HealthBehaviour; HUD will not show.", this);
                return;
            }

            this.Bus.Publish(new BossEncounterStartedSignal
            {
                RoomId = this.ResolveRoomId(),
                Boss = boss,
                BossName = this.gameObject.name,
            });
        }

        private void ConfigureClearTracker()
        {
            this.clearTracker.Configure(this.Bus, this.ResolveRoomId());
        }

        private void BeginClearTracking()
        {
            if (this.clearTrackingStarted)
            {
                return;
            }

            this.clearTrackingStarted = true;
            this.ConfigureClearTracker();
            this.clearTracker.Reset();

            var boss = this.GetComponent<HealthBehaviour>();
            if (boss == null)
            {
                Debug.LogError(
                    "[BossEncounterActivator] Boss armed without HealthBehaviour — room clear will stall.",
                    this);
                return;
            }

            this.clearTracker.Register(boss.GetEntityId());
        }

        private void OnDied(DiedSignal signal)
        {
            if (!this.clearTrackingStarted || !this.clearTracker.TryConsumeDeath(signal))
            {
                return;
            }

            this.clearTracker.TryPublishCleared(
                isCleared: this.clearTracker.TrackedAliveCount == 0,
                suppressClearFanfare: true);
        }

        private string ResolveRoomId()
        {
            if (this.room != null && !string.IsNullOrEmpty(this.room.RoomId))
            {
                return this.room.RoomId;
            }

            return BossClearFlow.DefaultRoomId;
        }

        private void InjectPlayerIntoTargetContext()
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
            var targetContext = this.GetComponent<IPlayerTargetContext>();
            targetContext?.SetPlayerTarget(playerRoot);
        }

        private void OnRoomPlayerEntered(RoomModule entered)
        {
            if (this.room != null && !this.room.InhabitantsUnlocked)
            {
                return;
            }

            this.Arm();
            this.PublishIfStarted(this.encounterState.NotifyPlayerEntered());
        }

        private void ResolveReferences()
        {
            if (this.room == null)
            {
                this.room = EncounterRoomResolver.Resolve(this);
            }

            if (this.combatBehaviours == null || this.combatBehaviours.Length == 0)
            {
                this.combatBehaviours = this.CollectCombatBehaviours();
            }
        }

        private Behaviour[] CollectCombatBehaviours()
        {
            var list = new List<Behaviour>(5);

            var agent = this.GetComponent<BehaviorGraphAgent>();
            if (agent != null)
            {
                list.Add(agent);
            }

            var targetSensor = this.GetComponent<PlayerTargetSensor>();
            if (targetSensor != null)
            {
                list.Add(targetSensor);
            }

            var arenaSensor = this.GetComponent<ArenaBoundsSensor>();
            if (arenaSensor != null)
            {
                list.Add(arenaSensor);
            }

            var phaseSensor = this.GetComponent<CombatPhaseSensor>();
            if (phaseSensor != null)
            {
                list.Add(phaseSensor);
            }

            var contact = this.GetComponent<ContactDamageBehaviour>();
            if (contact != null)
            {
                list.Add(contact);
            }

            return list.ToArray();
        }

        private void SetCombatEnabled(bool enabled)
        {
            if (this.combatBehaviours == null)
            {
                return;
            }

            for (var i = 0; i < this.combatBehaviours.Length; i++)
            {
                var behaviour = this.combatBehaviours[i];
                if (behaviour != null)
                {
                    behaviour.enabled = enabled;
                }
            }
        }
    }
}
