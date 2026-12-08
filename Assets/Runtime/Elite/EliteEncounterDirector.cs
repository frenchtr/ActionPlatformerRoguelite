using System;
using System.Collections.Generic;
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
    public sealed class EliteEncounterDirector : MonoBehaviour, IDormantEncounter, IEncounterBudgetDebugSource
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
            snapshot.PointCount = this.spawnPoints != null ? this.spawnPoints.Length : 0;
            snapshot.WaveCount = 1;
            snapshot.Budgets.Add(this.waveBudget);
            snapshot.SlotBudget = this.waveBudget;
            snapshot.OpenedBudget = this.openedBudget;
            snapshot.Cap = this.openedBudget >= 0
                ? this.openedCap
                : WaveSpawnLayout.ResolveCount(int.MaxValue, snapshot.PointCount);
            snapshot.Alive = this.AliveCount;
            if (this.waveOpened)
            {
                snapshot.WaveIndex = 0;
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
                this.plan != null ? this.plan.Entries : System.Array.Empty<EncounterPlanEntry>(),
                this.openedBudget,
                this.openedPrefabs,
                snapshot.Picks,
                out var spent,
                out var remainder,
                eliteRoom: true,
                isElite: IsElitePrefab);
            snapshot.Spent = spent;
            snapshot.Remainder = remainder;
        }

        internal void RememberPlan(GameObject[] prefabs, int budget, int cap, Vector3[] chosen)
        {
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

        internal int WaveBudget => this.AffordableBudget();

        internal int WaveCeiling => this.waveBudget;

        internal static bool IsElitePrefab(GameObject prefab)
        {
            return prefab != null && prefab.GetComponent<EliteMarker>() != null;
        }

        internal void SpendSpawn(GameObject prefab)
        {
            this.ResolveBudget().Spend(this.CostOf(prefab));
        }

        private int AffordableBudget()
        {
            var wallet = this.ResolveBudget();
            return this.waveBudget < wallet.Current ? this.waveBudget : wallet.Current;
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
