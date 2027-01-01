using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.Signals;
using Unity.Behavior;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss
{
    /// <summary>
    /// Keeps boss combat dormant until the run unlocks the boss room (preceding Gate)
    /// or the player enters an already-unlocked room. Prefetch can load Boss early;
    /// without this the Behavior graph would fight off-screen.
    /// The fight itself waits for <see cref="BossEncounterBuildUp"/>: combat stays off
    /// until that Timeline ends. <see cref="BossEncounterStartedSignal"/> is published
    /// when the build-up starts (armed and the player is in the room).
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

        private EncounterSession session;
        private BossArmScript armScript;
        private RoomArmingView armingView;
        private bool combatBegun;

        private ISignalBus Bus => this.signalBus;

        public bool IsArmed
        {
            get
            {
                this.EnsureInitialized();
                return this.session != null && this.session.HasBegun;
            }
        }

        public bool IsDormant
        {
            get
            {
                this.EnsureInitialized();
                return this.session == null || this.session.IsDormant;
            }
        }

        private void Awake()
        {
            this.EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (this.session != null)
            {
                return;
            }

            this.armScript = new BossArmScript(this);
            this.session = new EncounterSession(this.armScript);
            this.session.ClearKind = RoomClearKind.Boss;
            this.armScript.AttachTracker(this.session.Tracker);
            this.session.SetRoomIdSource(this.ResolveRoomId);
            this.ResolveReferences();
            this.SetCombatEnabled(false);

            if (this.room == null)
            {
                Debug.LogWarning(
                    "[BossEncounterActivator] No Room found in scene — arming immediately so the boss is not permanently dormant.",
                    this);
                this.session.Bind(this.BuildPolicy(), null, this.Bus, this.ResolveRoomId());
                return;
            }

            this.session.Configure(this.Bus, this.ResolveRoomId());
        }

        public void Wake()
        {
            this.Arm();
        }

        /// <summary>
        /// Arms the encounter. Safe to call more than once. Combat stays off until the build-up ends.
        /// </summary>
        public void Arm()
        {
            this.ApplyEncounterScaleOnce();
            this.session.Configure(this.Bus, this.ResolveRoomId());
            this.session.Wake();
        }

        /// <summary>
        /// Stops combat and publishes one clear without killing the boss, so the death Timeline does not play.
        /// </summary>
        public string DebugForceClear()
        {
            if (this.session == null)
            {
                return "No boss encounter session.";
            }

            var already = this.session.Tracker.HasPublishedCleared;
            this.combatBegun = true;
            this.SetCombatEnabled(false);
            this.session.Configure(this.Bus, this.ResolveRoomId());
            if (this.IsDormant)
            {
                this.Arm();
            }

            this.session.Tracker.ClearAlive();
            if (!already)
            {
                this.session.DebugForceCleared();
            }

            var roomId = this.ResolveRoomId();
            if (string.IsNullOrEmpty(roomId))
            {
                roomId = "Boss";
            }

            return already
                ? $"Boss '{roomId}' was already cleared."
                : $"Cleared boss '{roomId}'.";
        }

        private bool encounterScaleApplied;

        private void ApplyEncounterScaleOnce()
        {
            if (this.encounterScaleApplied)
            {
                return;
            }

            this.encounterScaleApplied = true;
            EncounterThreatAdapter.ApplySpawn(this.gameObject, this.GetComponentInParent<EncounterThreatAdapter>());
        }

        /// <summary>
        /// Enables boss combat behaviours. Safe to call more than once.
        /// </summary>
        public void BeginCombat()
        {
            if (this.combatBegun)
            {
                return;
            }

            this.combatBegun = true;
            this.SetCombatEnabled(true);

            // Disabled from Awake, so the graph has not been ticking. Restart
            // initialises it when Awake was skipped and starts it before the
            // sensors write the player into the blackboard.
            this.GetComponent<BehaviorGraphAgent>()?.Restart();
            this.RefreshCombatSensors();
        }

        private void OnEnable()
        {
            this.EnsureInitialized();
            this.session.Configure(this.Bus, this.ResolveRoomId());
            this.session.OnHostEnabled(this.BuildPolicy(), this.CurrentView());
        }

        private void Start()
        {
            var routine = this.session.RunStart(this.BuildPolicy(), this.CurrentView());
            routine.MoveNext();
        }

        private void OnDisable()
        {
            this.session.OnHostDisabled();
        }

        private void Update()
        {
            this.session.Tick(Time.deltaTime);
        }

        private void OnRoomPlayerEntered(RoomModule entered)
        {
            _ = entered;
            this.session.NotifyPlayerEntered();
        }

        private EncounterArmingPolicy BuildPolicy()
        {
            return new EncounterArmingPolicy
            {
                ListenForEnter = true,
                SettleFramesBeforeInsideCheck = 0,
                ArmWhenRoomMissing = true,
            };
        }

        private IRoomArmingView CurrentView()
        {
            if (this.room == null)
            {
                return null;
            }

            if (this.armingView == null || this.armingView.Source != this.room)
            {
                this.armingView = new RoomArmingView(this.room);
            }

            return this.armingView;
        }

        internal ISignalBus SignalBus => this.Bus;

        internal bool PlayerAlreadyInside => this.room == null || this.room.IsPlayerInside();

        internal string ResolveRoomId()
        {
            return this.room != null ? this.room.RoomId : null;
        }

        internal void InjectPlayerIntoTargetContext()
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

        internal void RefreshCombatSensors()
        {
            this.GetComponent<PlayerTargetSensor>()?.Refresh();
            this.GetComponent<ArenaBoundsSensor>()?.RefreshArena();
        }

        internal void SetCombatEnabled(bool enabled)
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

        private void ResolveReferences()
        {
            if (this.room == null)
            {
                this.room = RoomPassages.AsRoom(EncounterRoomResolver.Resolve(this));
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

            return list.ToArray();
        }
    }
}
