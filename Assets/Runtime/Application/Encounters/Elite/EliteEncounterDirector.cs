using System;
using System.Collections;
using System.Collections.Generic;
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
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite
{
    /// <summary>
    /// Plays the room's formation schedule, then publishes <see cref="RoomClearedSignal"/> when the last wave is empty.
    /// Prefetch may load the Elite scene early. The session stays <see cref="IDormantEncounter">dormant</see>
    /// until the run unlocks the room (preceding Gate) or <see cref="startOnEnable"/> begins immediately.
    /// When <see cref="beginOnRoomEnter"/> is set, the squad spawns in place and keeps its AI idle
    /// until the player is inside.
    /// </summary>
    public sealed class EliteEncounterDirector : MonoBehaviour, IDormantEncounter, IEncounterBudgetDebugSource
    {
        public const string DefaultRoomId = "Elite";

        /// <summary>
        /// Additive loads sit on the origin for a frame. Same wait a horde uses so that
        /// overlap does not arm the fight before the module is on the chain.
        /// </summary>
        private const int EliteSettleFrames = 2;

        [SerializeField]
        private RoomModule room;

        [SerializeField]
        [Tooltip("Prices for enemy prefabs. Formations decide who appears.")]
        private SpawnTable spawnTable;

        [SerializeField]
        [Tooltip("Candidate places one enemy can spawn. A wave uses at most 60% of these.")]
        private Transform[] spawnPoints = Array.Empty<Transform>();

        [SerializeField]
        [Tooltip("Lineups this room can field. The schedule picks one per wave.")]
        private Formation[] formations = Array.Empty<Formation>();

        [SerializeField]
        [Min(0)]
        [Tooltip("Most of the wallet this room may spend. Zero leaves the wallet as the cap.")]
        private int maximumBudget;

        private bool scheduleBuilt;

        private PlannedWave[] schedule = Array.Empty<PlannedWave>();

        private int openedWaveIndex = -1;

        private string openedFormation;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private bool startOnEnable;

        [SerializeField]
        private bool beginOnRoomEnter = true;

        [SerializeField]
        [Min(0f)]
        [Tooltip("How long a later wave's portal grows before that enemy appears. Zero spawns the wave immediately. The opening wave is already in the room.")]
        private float telegraphSeconds = SpawnTelegraphTiming.WarningSeconds;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        [Tooltip("Optional. When unset, taken from ScriptablePlayerService when the elite spawns.")]
        private Transform player;

        private EncounterSession session;
        private EliteSquadScript squadScript;
        private RoomArmingView armingView;
        private System.Random random;
        private int openedBudget = -1;
        private int openedCap;
        private GameObject[] openedPrefabs = System.Array.Empty<GameObject>();
        private Vector3[] chosenPoints = System.Array.Empty<Vector3>();
        private EncounterBudget localBudget;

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
            this.EnsureSession();
        }

        /// <summary>
        /// Edit Mode tests, and a host enabled before Awake, can reach OnEnable first.
        /// Building the session here keeps arming safe either way.
        /// </summary>
        private void EnsureSession()
        {
            if (this.session != null)
            {
                return;
            }

            if (this.room == null)
            {
                this.room = RoomPassages.AsRoom(EncounterRoomResolver.Resolve(this));
            }

            this.squadScript = new EliteSquadScript(this);
            this.session = new EncounterSession(this.squadScript);
            this.session.SuppressClearFanfare = true;
            this.session.HoldExit = true;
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
        /// Caps what this room may spend. Ignored once the schedule has been built.
        /// Zero spends the run purse.
        /// </summary>
        public void SetMaximumBudget(int budget)
        {
            if (this.scheduleBuilt)
            {
                return;
            }

            this.maximumBudget = budget > 0 ? budget : 0;
        }

        internal void BuildSchedule()
        {
            if (this.scheduleBuilt)
            {
                return;
            }

            HordeBudgetPace.ApplyWallet(this.ResolveBudget());
            this.maximumBudget = HordeBudgetPace.ResolveSpendCap(this.maximumBudget);
            HordeBudgetPace.BeginSample(this.maximumBudget);
            var wallet = this.ResolveBudget();
            var points = this.spawnPoints != null ? this.spawnPoints.Length : 0;
            this.schedule = FormationSchedule.Build(
                this.formations,
                this.spawnTable != null ? this.spawnTable.Entries : Array.Empty<SpawnTableEntry>(),
                wallet.Current,
                this.maximumBudget,
                points,
                FormationSchedule.IsElitePrefab);
            this.scheduleBuilt = true;
        }

        /// <summary>
        /// Fills a debug snapshot of the elite squad the budget bought.
        /// </summary>
        public void CopyBudgetDebug(EncounterBudgetDebugSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return;
            }

            snapshot.Clear();
            snapshot.Kind = "elite";
            snapshot.RoomId = this.RoomId;
            snapshot.Armed = this.HasBegun;
            snapshot.Cleared = this.IsCleared;
            var wallet = this.ResolveBudget();
            snapshot.WalletCurrent = wallet.Current;
            snapshot.WalletCeiling = wallet.Ceiling;
            snapshot.EliteRoom = true;
            snapshot.RoomMaximum = this.maximumBudget;
            snapshot.PointCount = this.spawnPoints != null ? this.spawnPoints.Length : 0;
            var listed = this.scheduleBuilt ? this.schedule : this.Preview();
            snapshot.WaveCount = listed.Length;
            for (var i = 0; i < listed.Length; i++)
            {
                snapshot.Budgets.Add(listed[i].Share);
            }

            snapshot.OpenedBudget = this.openedBudget;
            snapshot.SlotBudget = this.openedBudget;
            snapshot.FormationName = this.openedFormation;
            snapshot.Cap = this.openedBudget >= 0
                ? this.openedCap
                : WaveSpawnLayout.ResolveCount(int.MaxValue, snapshot.PointCount);
            snapshot.Alive = this.AliveCount;
            snapshot.Waiting = this.squadScript != null && this.squadScript.IsWaitingToSpawn;
            snapshot.Telegraph = this.squadScript != null ? this.squadScript.PreSpawnProgress : 0f;
            if (this.openedWaveIndex >= 0)
            {
                snapshot.WaveIndex = this.openedWaveIndex;
            }

            CopyPoints(this.spawnPoints, snapshot.Candidates);
            for (var i = 0; i < this.chosenPoints.Length; i++)
            {
                snapshot.Chosen.Add(this.chosenPoints[i]);
            }

            if (this.openedBudget < 0)
            {
                return;
            }

            EncounterBudgetDebug.Describe(
                this.spawnTable != null ? this.spawnTable.Entries : System.Array.Empty<SpawnTableEntry>(),
                this.openedBudget,
                this.openedPrefabs,
                snapshot.Picks,
                out var spent,
                out var remainder,
                isElite: FormationSchedule.IsElitePrefab);
            snapshot.Spent = spent;
            snapshot.Remainder = remainder;
        }

        internal void RememberPlan(int waveIndex, GameObject[] prefabs, int budget, int cap, string formationName, Vector3[] chosen)
        {
            this.openedWaveIndex = waveIndex;
            this.openedFormation = formationName;
            this.openedPrefabs = prefabs ?? System.Array.Empty<GameObject>();
            this.openedBudget = budget > 0 ? budget : 0;
            this.openedCap = cap > 0 ? cap : 0;
            if (chosen == null || chosen.Length == 0)
            {
                this.chosenPoints = System.Array.Empty<Vector3>();
                return;
            }

            this.chosenPoints = new Vector3[chosen.Length];
            System.Array.Copy(chosen, this.chosenPoints, chosen.Length);
        }

        private static void CopyPoints(Transform[] points, List<Vector3> destination)
        {
            if (points == null)
            {
                return;
            }

            for (var i = 0; i < points.Length; i++)
            {
                if (points[i] != null)
                {
                    destination.Add(points[i].position);
                }
            }
        }

        public void BeginEncounter()
        {
            this.EnsureSession();
            this.session.Configure(this.Bus, this.ReadShellRoomId());
            this.session.Wake();
        }

        internal bool WaitsForRoomEnter => this.beginOnRoomEnter && !this.startOnEnable;

        internal bool IsPlayerInsideRoom => this.room != null && this.room.IsPlayerInside();

        internal WaveEncounterState WaveState => this.squadScript?.WaveState;

        /// <summary>
        /// Ends the fight and publishes one <see cref="RoomClearedSignal"/>.
        /// </summary>
        public string DebugForceClear()
        {
            if (this.session == null || this.squadScript == null)
            {
                return $"No encounter session for '{this.RoomId}'.";
            }

            var already = this.session.Tracker.HasPublishedCleared;
            this.session.Configure(this.Bus, this.ReadShellRoomId());
            if (this.IsDormant)
            {
                this.Wake();
            }

            var removed = this.squadScript.DebugForceClear();
            if (!already)
            {
                this.session.DebugForceCleared();
            }

            return already
                ? $"Elite '{this.RoomId}' was already cleared (removed={removed})."
                : $"Cleared elite '{this.RoomId}' (removed={removed}).";
        }

        private void OnEnable()
        {
            this.EnsureSession();
            this.session.Configure(this.Bus, this.ReadShellRoomId());
            this.session.OnHostEnabled(this.BuildPolicy(), this.CurrentView());
        }

        private IEnumerator Start()
        {
            return this.session.RunStart(this.BuildPolicy(), this.CurrentView());
        }

        private void OnDisable()
        {
            this.squadScript?.ClearTelegraph();
            this.session?.OnHostDisabled();
        }

        private void Update()
        {
            this.TickEncounter(Time.deltaTime);
        }

        private void TickEncounter(float deltaTime)
        {
            this.session?.Tick(deltaTime);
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
                SettleFramesBeforeInsideCheck = EliteSettleFrames,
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
            if (HordeBudgetPace.TryCompleteSample(Time.time))
            {
                HordeBudgetPace.ApplyWallet(this.ResolveBudget());
            }

            Debug.Log($"[EliteEncounterDirector] {this.RoomId} CLEARED", this);
        }

        private string ReadShellRoomId()
        {
            return this.room != null ? this.room.RoomId : null;
        }

        internal SpawnTable SpawnTable => this.spawnTable;

        internal Formation[] Formations => this.formations;

        internal PlannedWave[] Schedule => this.schedule;

        internal Transform[] SpawnPoints => this.spawnPoints;

        internal float TelegraphSeconds => this.telegraphSeconds;

        internal int WaveCount => this.scheduleBuilt && this.schedule != null ? this.schedule.Length : 0;

        internal void SpendSpawn(GameObject prefab)
        {
            this.ResolveBudget().Spend(this.CostOf(prefab));
        }

        private PlannedWave[] Preview()
        {
            var wallet = this.ResolveBudget();
            var points = this.spawnPoints != null ? this.spawnPoints.Length : 0;
            return FormationSchedule.Build(
                this.formations,
                this.spawnTable != null ? this.spawnTable.Entries : Array.Empty<SpawnTableEntry>(),
                wallet.Current,
                this.maximumBudget,
                points,
                FormationSchedule.IsElitePrefab);
        }

        private EncounterBudget ResolveBudget()
        {
            var shared = EncounterBudgetHost.Shared;
            if (shared != null)
            {
                return shared;
            }

            return this.localBudget ??= EncounterBudget.CreateFull();
        }

        private int CostOf(GameObject prefab)
        {
            if (prefab == null || this.spawnTable == null)
            {
                return 0;
            }

            var entries = this.spawnTable.Entries;
            for (var i = 0; i < entries.Count; i++)
            {
                if (entries[i].Prefab == prefab)
                {
                    return entries[i].Cost > 0 ? entries[i].Cost : 0;
                }
            }

            return 0;
        }

        internal System.Random Random => this.random ??= new System.Random();

        internal ScriptablePlayerService PlayerService => this.playerService;

        internal Transform Player
        {
            get => this.player;
            set => this.player = value;
        }
    }
}
