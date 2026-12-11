using System;
using System.Collections;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Encounter (combat) director for a spatial room shell.
    /// <para>
    /// Folder note: <c>Assets/Runtime/Rooms</c> = place/shell; <c>Assets/Runtime/Room</c> = encounter/waves.
    /// Prefer <see cref="IRoomIdentity"/> from the parent shell for <see cref="RoomId"/>.
    /// </para>
    /// Prefetch may load Horde scenes early. The session stays <see cref="IDormantEncounter">dormant</see>
    /// until the run unlocks the room (preceding Gate) or <see cref="startOnEnable"/> begins immediately.
    /// When <see cref="beginOnRoomEnter"/> is set, spawned enemies stay in place with their AI idle
    /// until the player is inside.
    /// </summary>
    public class RoomWaveDirector : MonoBehaviour, IDormantEncounter, IEncounterBudgetDebugSource
    {
        private const int HordeSettleFrames = 2;

        [SerializeField]
        private string roomId = "FirstArena";

        [SerializeField]
        private RoomModule room;

        [SerializeField]
        [Tooltip("Candidate places one enemy can spawn. A wave uses at most 60% of these, one enemy per chosen point. Keep points about 1.25 apart, and place enough that the largest wave still leaves points empty.")]
        private Transform[] spawnPoints;

        [SerializeField]
        [Tooltip("Prices for enemy prefabs. Formations decide who appears.")]
        private SpawnTable spawnTable;

        [SerializeField]
        [Tooltip("Lineups this room can field. The schedule picks one per wave.")]
        private Formation[] formations = Array.Empty<Formation>();

        [SerializeField]
        [Min(0)]
        [Tooltip("Most of the wallet this room may spend. Zero uses the run's horde pace cap.")]
        private int maximumBudget;

        private bool scheduleBuilt;

        private int latchedWaveCount;

        private PlannedWave[] schedule = Array.Empty<PlannedWave>();

        private string openedFormation;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private bool startOnEnable = true;

        [SerializeField]
        private bool beginOnRoomEnter;

        [SerializeField]
        [Tooltip("When enabled, waves loop forever and RoomCleared is never published (testing).")]
        private bool endlessMode;

        [SerializeField]
        [Min(0f)]
        private float telegraphSeconds = SpawnTelegraphTiming.WarningSeconds;

        [SerializeField]
        private SquadCoordinator squadCoordinator;

        private WaveEncounterState state;
        private EncounterSession session;
        private WaveScript waveScript;
        private RoomArmingView armingView;
        private System.Random random;
        private int openedBudget = -1;
        private int openedCap;
        private Vector3[] chosenPoints = System.Array.Empty<Vector3>();
        private EncounterBudget localBudget;

        private ISignalBus Bus => this.signalBus != null
            ? this.signalBus
            : ApplicationManager.Instance?.Service?.SignalBus;

        public string RoomId => this.roomId;

        public bool IsCleared => this.waveScript != null && this.waveScript.IsCleared;

        public bool EndlessMode => this.endlessMode;

        public int AliveCount => this.state?.AliveCount ?? 0;

        public int WaveIndex => this.state?.WaveIndex ?? -1;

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
                this.room = EncounterRoomResolver.Resolve(this);
            }

            if (this.squadCoordinator == null)
            {
                this.squadCoordinator = this.GetComponent<SquadCoordinator>()
                    ?? this.GetComponentInParent<SquadCoordinator>();
            }

            this.waveScript = new WaveScript(this);
            this.session = new EncounterSession(this.waveScript);
            this.waveScript.AttachTracker(this.session.Tracker);
            this.session.ClearedPublished += this.OnClearedPublished;
            this.session.SetRoomIdSource(this.ReadClearRoomId);
            this.SyncRoomIdFromIdentity();
            this.session.Configure(this.Bus, this.ReadClearRoomId());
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
                this.session?.SetRoomId(this.roomId);
            }
        }

        /// <summary>
        /// Starts the wave encounter. Safe to call more than once.
        /// When <see cref="beginOnRoomEnter"/> is set, spawned AI stays idle until the player is inside.
        /// </summary>
        public void BeginEncounter()
        {
            this.EnsureSession();
            this.session.Configure(this.Bus, this.ReadClearRoomId());
            this.session.Wake();
            // #region agent log
            try { var _run = UnityEngine.Object.FindAnyObjectByType<RunController>(); var _idx = _run != null ? _run.CurrentChainIndex : -999; var _has5 = _run != null && _run.RoomLoader != null && _run.RoomLoader.TryGet(5, out _); var _p = GameObject.FindGameObjectWithTag("Player"); System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"H1\",\"location\":\"RoomWaveDirector.BeginEncounter\",\"message\":\"waves began\",\"data\":{\"roomId\":\"" + this.roomId + "\",\"scene\":\"" + this.gameObject.scene.name + "\",\"chainIndex\":" + _idx + ",\"hasGate5\":" + _has5.ToString().ToLower() + ",\"indexBehindHorde02\":" + (_idx < 4).ToString().ToLower() + ",\"playerPos\":\"" + (_p != null ? _p.transform.position.ToString("F2") : "n/a") + "\"},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion
        }

        internal bool WaitsForRoomEnter => this.beginOnRoomEnter && !this.startOnEnable;

        internal bool IsPlayerInsideRoom => this.room != null && this.room.IsPlayerInside();

        /// <summary>
        /// Caps what this room may spend. Ignored once the schedule has been built.
        /// Zero defers to <see cref="HordeBudgetPace"/> when the schedule is built.
        /// </summary>
        public void SetMaximumBudget(int budget)
        {
            if (this.scheduleBuilt)
            {
                return;
            }

            this.maximumBudget = budget > 0 ? budget : 0;
        }

        /// <summary>
        /// Builds the wave list from the wallet, the room maximum, and the formations.
        /// A second call keeps the schedule the encounter already opened.
        /// </summary>
        internal void BuildSchedule()
        {
            if (this.scheduleBuilt)
            {
                return;
            }

            HordeBudgetPace.ApplyWallet(this.ResolveBudget());
            this.maximumBudget = HordeBudgetPace.ResolveSpendCap(this.maximumBudget);
            HordeBudgetPace.BeginSample(this.maximumBudget);
            this.schedule = this.Preview();
            if (this.latchedWaveCount > 0 && this.schedule.Length != this.latchedWaveCount)
            {
                this.schedule = FitWaveCount(this.schedule, this.latchedWaveCount);
            }
            else
            {
                this.latchedWaveCount = this.schedule.Length;
            }

            this.scheduleBuilt = true;
        }

        private static PlannedWave[] FitWaveCount(PlannedWave[] waves, int count)
        {
            var fitted = new PlannedWave[count];
            for (var i = 0; i < count; i++)
            {
                if (waves != null && waves.Length > 0)
                {
                    fitted[i] = waves[i < waves.Length ? i : waves.Length - 1];
                }
            }

            return fitted;
        }

        /// <summary>
        /// Fills a debug snapshot of the wave that is open and the budget the next open will read.
        /// </summary>
        public void CopyBudgetDebug(EncounterBudgetDebugSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return;
            }

            snapshot.Clear();
            snapshot.Kind = "horde";
            snapshot.RoomId = this.RoomId;
            snapshot.Armed = this.HasBegun;
            snapshot.Cleared = this.IsCleared;
            snapshot.Endless = this.endlessMode;
            var wallet = this.ResolveBudget();
            snapshot.WalletCurrent = wallet.Current;
            snapshot.WalletCeiling = wallet.Ceiling;
            snapshot.PointCount = this.spawnPoints != null ? this.spawnPoints.Length : 0;
            snapshot.RoomMaximum = this.maximumBudget;
            var listed = this.scheduleBuilt ? this.schedule : this.Preview();
            snapshot.WaveCount = listed.Length;
            this.CopyBudgets(snapshot, listed);
            this.CopyCandidates(snapshot);
            this.CopyChosen(snapshot);

            if (this.state != null && this.state.TryCopyOpenedWave(out var wave))
            {
                snapshot.WaveIndex = this.state.WaveIndex;
                snapshot.Loop = this.state.LoopsCompleted;
                snapshot.Alive = this.state.AliveCount;
                snapshot.Waiting = this.state.IsWaitingToSpawn;
                snapshot.Telegraph = this.state.PreSpawnProgress;
                snapshot.OpenedBudget = this.openedBudget;
                snapshot.SlotBudget = this.openedBudget;
                snapshot.FormationName = this.openedFormation;
                snapshot.Cap = this.openedCap;
                EncounterBudgetDebug.Describe(
                    this.spawnTable != null ? this.spawnTable.Entries : System.Array.Empty<SpawnTableEntry>(),
                    this.openedBudget,
                    wave.Prefabs,
                    snapshot.Picks,
                    out var spent,
                    out var remainder,
                    isElite: FormationSchedule.IsElitePrefab);
                snapshot.Spent = spent;
                snapshot.Remainder = remainder;
                return;
            }

            snapshot.Cap = WaveSpawnLayout.ResolveCount(int.MaxValue, snapshot.PointCount);
            if (listed.Length > 0)
            {
                snapshot.SlotBudget = listed[0].Share;
                snapshot.FormationName = listed[0].FormationName;
            }
        }

        /// <summary>Debug: kill every non-player <see cref="KillableBehaviour"/> in this director's scene.</summary>
        public int DebugKillEnemies()
        {
            return this.waveScript.DebugKillEnemies();
        }

        /// <summary>
        /// Debug: remove living wave members without death signals, then advance the wave state once.
        /// </summary>
        public string DebugSkipWave()
        {
            var message = this.waveScript.DebugSkipWave();
            this.session.PublishIfCleared();
            return message;
        }

        /// <summary>
        /// Ends the fight and publishes one <see cref="RoomClearedSignal"/>, including endless mode.
        /// </summary>
        public string DebugForceClear()
        {
            if (this.session == null || this.waveScript == null)
            {
                return $"No encounter session for '{this.RoomId}'.";
            }

            var already = this.session.Tracker.HasPublishedCleared;
            this.session.Configure(this.Bus, this.ReadClearRoomId());
            if (this.IsDormant)
            {
                this.Wake();
            }

            var removed = this.waveScript.DebugForceClear();
            if (!already)
            {
                this.session.DebugForceCleared();
            }

            return already
                ? $"Horde '{this.RoomId}' was already cleared (removed={removed})."
                : $"Cleared horde '{this.RoomId}' (removed={removed}).";
        }

        private void OnEnable()
        {
            this.EnsureSession();
            this.session.Configure(this.Bus, this.ReadClearRoomId());
            this.session.OnHostEnabled(this.BuildPolicy(), this.CurrentView());
        }

        private IEnumerator Start()
        {
            return this.session.RunStart(this.BuildPolicy(), this.CurrentView());
        }

        private void OnDisable()
        {
            this.session.OnHostDisabled();
            this.waveScript.ClearTelegraph();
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

        private void SpawnWave(WaveDefinition wave)
        {
            this.waveScript.SpawnWave(wave);
        }

        private void TickEncounter(float deltaTime)
        {
            this.session.Tick(deltaTime);
        }

        private EncounterArmingPolicy BuildPolicy()
        {
            return new EncounterArmingPolicy
            {
                StartOnEnable = this.startOnEnable,
                ListenForEnter = this.beginOnRoomEnter,
                UnlockOnImmediateStart = this.startOnEnable,
                SettleFramesBeforeInsideCheck = HordeSettleFrames,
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

            Debug.Log($"[RoomWaveDirector] {this.ReadClearRoomId()} CLEARED", this);
        }

        private string ReadClearRoomId()
        {
            if (this.room != null && !string.IsNullOrEmpty(this.room.RoomId))
            {
                return this.room.RoomId;
            }

            return this.roomId;
        }

        internal void RememberChosenPoints(Vector3[] points)
        {
            if (points == null || points.Length == 0)
            {
                this.chosenPoints = System.Array.Empty<Vector3>();
                return;
            }

            this.chosenPoints = new Vector3[points.Length];
            System.Array.Copy(points, this.chosenPoints, points.Length);
        }

        internal Transform[] WaveSpawnPoints => this.spawnPoints;

        internal int WaveCount => this.scheduleBuilt && this.schedule != null ? this.schedule.Length : 0;

        internal void SpendSpawn(GameObject prefab)
        {
            this.ResolveBudget().Spend(this.CostOf(prefab));
        }

        internal WaveDefinition PlanWave(int waveIndex)
        {
            var wallet = this.ResolveBudget();
            if (this.endlessMode
                && waveIndex == 0
                && this.state != null
                && this.state.LoopsCompleted > 0)
            {
                wallet.Fill();
                this.scheduleBuilt = false;
            }

            this.BuildSchedule();
            var pointCount = this.spawnPoints != null ? this.spawnPoints.Length : 0;
            this.openedCap = WaveSpawnLayout.ResolveCount(int.MaxValue, pointCount);
            if (this.schedule == null || waveIndex < 0 || waveIndex >= this.schedule.Length)
            {
                this.openedBudget = 0;
                this.openedFormation = null;
                return new WaveDefinition
                {
                    Count = 0,
                    Prefabs = Array.Empty<GameObject>(),
                };
            }

            var wave = this.schedule[waveIndex];
            this.openedBudget = wave.Share;
            this.openedFormation = wave.FormationName;
            var prefabs = wave.Prefabs ?? Array.Empty<GameObject>();
            return new WaveDefinition
            {
                Count = prefabs.Length,
                Prefabs = prefabs,
            };
        }

        internal float WaveTelegraphSeconds => this.telegraphSeconds;

        internal ScriptablePlayerService WavePlayerService => this.playerService;

        internal SquadCoordinator WaveSquad
        {
            get => this.squadCoordinator;
            set => this.squadCoordinator = value;
        }

        internal WaveEncounterState WaveState
        {
            get => this.state;
            set => this.state = value;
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

        private void CopyBudgets(EncounterBudgetDebugSnapshot snapshot, PlannedWave[] waves)
        {
            if (waves == null)
            {
                return;
            }

            for (var i = 0; i < waves.Length; i++)
            {
                snapshot.Budgets.Add(waves[i].Share);
            }
        }

        private void CopyCandidates(EncounterBudgetDebugSnapshot snapshot)
        {
            if (this.spawnPoints == null)
            {
                return;
            }

            for (var i = 0; i < this.spawnPoints.Length; i++)
            {
                if (this.spawnPoints[i] != null)
                {
                    snapshot.Candidates.Add(this.spawnPoints[i].position);
                }
            }
        }

        private void CopyChosen(EncounterBudgetDebugSnapshot snapshot)
        {
            for (var i = 0; i < this.chosenPoints.Length; i++)
            {
                snapshot.Chosen.Add(this.chosenPoints[i]);
            }
        }
    }
}
