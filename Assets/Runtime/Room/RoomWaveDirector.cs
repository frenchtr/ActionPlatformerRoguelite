using System;
using System.Collections;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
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
    /// Prefetch may load Horde scenes early. Encounters stay <see cref="IDormantEncounter">dormant</see>
    /// until the run unlocks the room (preceding Gate) or <see cref="startOnEnable"/> begins immediately.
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
        private EncounterPlan plan;

        [SerializeField]
        [Tooltip("Spend this much of the encounter plan on each wave. The next wave that has not opened its wait yet reads the current value.")]
        private int[] waveBudgets = { 3, 5, 7 };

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
        /// </summary>
        public void BeginEncounter()
        {
            this.session.Configure(this.Bus, this.ReadClearRoomId());
            this.session.Wake();
        }

        /// <summary>
        /// Sets the budget for one wave. A wave that has already opened its wait keeps the plan
        /// it opened with. The next time that wave index opens, it spends this budget.
        /// </summary>
        public void SetWaveBudget(int waveIndex, int budget)
        {
            if (this.waveBudgets == null || waveIndex < 0 || waveIndex >= this.waveBudgets.Length)
            {
                return;
            }

            this.waveBudgets[waveIndex] = budget > 0 ? budget : 0;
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
            snapshot.WaveCount = this.WaveCount;
            this.CopyBudgets(snapshot);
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
                snapshot.SlotBudget = this.BudgetAt(this.state.WaveIndex);
                snapshot.Cap = this.openedCap;
                EncounterBudgetDebug.Describe(
                    this.plan != null ? this.plan.Entries : System.Array.Empty<EncounterPlanEntry>(),
                    this.openedBudget,
                    wave.Prefabs,
                    snapshot.Picks,
                    out var spent,
                    out var remainder);
                snapshot.Spent = spent;
                snapshot.Remainder = remainder;
                return;
            }

            snapshot.SlotBudget = this.BudgetAt(0);
            snapshot.Cap = WaveSpawnLayout.ResolveCount(int.MaxValue, snapshot.PointCount);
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

        private void OnEnable()
        {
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

        internal int WaveCount => this.waveBudgets != null ? this.waveBudgets.Length : 0;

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
            }

            var ceiling = this.BudgetAt(waveIndex);
            var budget = ceiling < wallet.Current ? ceiling : wallet.Current;
            var pointCount = this.spawnPoints != null ? this.spawnPoints.Length : 0;
            var cap = WaveSpawnLayout.ResolveCount(int.MaxValue, pointCount);
            this.random ??= new System.Random();
            var prefabs = EncounterBudgetPlanner.Plan(
                this.plan != null ? this.plan.Entries : Array.Empty<EncounterPlanEntry>(),
                budget,
                cap,
                this.random);
            this.openedBudget = budget;
            this.openedCap = cap;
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
            if (prefab == null || this.plan == null)
            {
                return 0;
            }

            var entries = this.plan.Entries;
            for (var i = 0; i < entries.Count; i++)
            {
                if (entries[i].Prefab == prefab)
                {
                    return entries[i].Cost > 0 ? entries[i].Cost : 0;
                }
            }

            return 0;
        }

        private int BudgetAt(int waveIndex)
        {
            if (this.waveBudgets == null || waveIndex < 0 || waveIndex >= this.waveBudgets.Length)
            {
                return 0;
            }

            return this.waveBudgets[waveIndex];
        }

        private void CopyBudgets(EncounterBudgetDebugSnapshot snapshot)
        {
            if (this.waveBudgets == null)
            {
                return;
            }

            for (var i = 0; i < this.waveBudgets.Length; i++)
            {
                snapshot.Budgets.Add(this.waveBudgets[i]);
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
