using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.Signals;
using UnityEngine;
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
        private RoomModule room;

        [SerializeField]
        private EncounterPlan plan;

        [SerializeField]
        [Tooltip("Candidate places one enemy can spawn. A wave uses at most 60% of these.")]
        private Transform[] spawnPoints = Array.Empty<Transform>();

        [SerializeField]
        [Min(0)]
        private int waveBudget = 6;

        [SerializeField]
        [Tooltip("Reserve catalog entries marked Guarantee Spawn before spending the rest of the budget.")]
        private bool applyGuarantees = true;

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

        private EncounterSession session;
        private EliteSquadScript squadScript;
        private RoomArmingView armingView;
        private bool waveOpened;
        private System.Random random;

        private ISignalBus Bus => this.signalBus;

        public string RoomId
        {
            get
            {
                var shellId = this.ReadShellRoomId();
                return string.IsNullOrEmpty(shellId) ? DefaultRoomId : shellId;
            }
        }

        public bool IsCleared => this.squadScript != null && this.squadScript.IsCleared;

        public int AliveCount => this.squadScript?.AliveCount ?? 0;

        public bool HasBegun => this.session != null && this.session.HasBegun;

        public bool IsDormant => this.session == null || this.session.IsDormant;

        private void Awake()
        {
            if (this.room == null)
            {
                this.room = EncounterRoomResolver.Resolve(this);
            }

            this.squadScript = new EliteSquadScript(this);
            this.session = new EncounterSession(this.squadScript);
            this.squadScript.AttachTracker(this.session.Tracker);
            this.session.ClearedPublished += this.OnClearedPublished;
            this.session.SetRoomIdSource(this.ReadShellRoomId);
            this.session.Configure(this.Bus, this.ReadShellRoomId());
        }

        public void Wake()
        {
            this.BeginEncounter();
        }

        /// <summary>
        /// Sets the budget for the single elite wave before it opens. Index 0 is that wave.
        /// Once the wave has opened, the squad already planned keeps its composition.
        /// </summary>
        public void SetWaveBudget(int waveIndex, int budget)
        {
            if (waveIndex != 0 || this.waveOpened)
            {
                return;
            }

            this.waveBudget = budget > 0 ? budget : 0;
        }

        public void BeginEncounter()
        {
            this.session.Configure(this.Bus, this.ReadShellRoomId());
            this.session.Wake();
        }

        private void OnEnable()
        {
            this.session.Configure(this.Bus, this.ReadShellRoomId());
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
                StartOnEnable = this.startOnEnable,
                ListenForEnter = this.beginOnRoomEnter,
                UnlockOnImmediateStart = this.startOnEnable,
                SettleFramesBeforeInsideCheck = 0,
                ArmWhenRoomMissing = false,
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

        private void OnClearedPublished()
        {
            Debug.Log($"[EliteEncounterDirector] {this.RoomId} CLEARED", this);
        }

        private string ReadShellRoomId()
        {
            return this.room != null ? this.room.RoomId : null;
        }

        internal EncounterPlan Plan => this.plan;

        internal Transform[] SpawnPoints => this.spawnPoints;

        internal int WaveBudget => this.waveBudget;

        internal bool ApplyGuarantees => this.applyGuarantees;

        internal System.Random Random => this.random ??= new System.Random();

        internal void MarkWaveOpened()
        {
            this.waveOpened = true;
        }

        internal ScriptablePlayerService PlayerService => this.playerService;

        internal Transform Player
        {
            get => this.player;
            set => this.player = value;
        }
    }
}
