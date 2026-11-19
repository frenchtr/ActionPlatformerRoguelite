using System;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.SceneManagement;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Process manager for a linear encounter chain with additive scene loads on <see cref="RoomSceneLoader"/>.
    /// Lives on the persistent Gameplay scene. Leaving any Hub through the first Gate begins a run;
    /// boss clear ends it; trailing Hub re-anchors the chain so loops can continue forever.
    /// Implements <see cref="IRunLifecycle"/>; pure advance policy lives in <see cref="EncounterChainNavigator"/>.
    /// </summary>
    public sealed class RunController : MonoBehaviour, IRunLifecycle
    {
        [Header("Chain")]
        [SerializeField]
        private EncounterChainDefinition encounterChainDefinition;

        [SerializeField]
        private int keepBehind = 1;

        [SerializeField]
        [Min(0)]
        [Tooltip("Chain modules to keep loaded ahead of the current index. On Play, also preloads this many from the start Hub before Begin Run.")]
        private int preloadAhead = 2;

        [SerializeField]
        [Tooltip("When the start Hub is present, also load a Gate snapped onto the Hub's west (previous) coupler so the left entrance is not an open gap.")]
        private bool preloadHubWestGate = true;

        [SerializeField]
        [Tooltip("When the trailing Hub is loaded after the boss walkout, also load a Gate snapped onto the Hub's east (next) coupler so the right exit is not an open gap.")]
        private bool preloadTrailingHubEastGate = true;

        [SerializeField]
        [Tooltip("Scene used for both start-Hub west and trailing-Hub east open-end plugs.")]
        private string hubWestGateSceneName = "Gate";

        [Header("Run")]
        [SerializeField]
        private bool beginOnStart;

        [SerializeField]
        private RunSession runSession;

        [SerializeField]
        private StarterKitDefinition defaultStarterKit;

        [Header("Participants")]
        [SerializeField]
        private Transform playerRoot;

        [Header("Dependencies")]
        [SerializeField]
        private RunEndTrackerBehaviour runEndTracker;

        [SerializeField]
        private RunMetaBootstrap runMetaBootstrap;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private readonly EncounterChainNavigator navigator = new();
        private RunHubChromePublisher hubChrome;
        private RoomSceneLoader roomLoader;
        private bool runActive;
        private bool beginInProgress;
        private bool reanchorInProgress;
        private Task prepareTask;
        private Gate wiredGate;
        private RoomModule wiredRoom;
        private bool subscribedToRunEnded;

        private EncounterChain chain => this.navigator.Chain;

        private int currentChainIndex => this.navigator.CurrentChainIndex;

        private int wiredAdvanceTargetIndex => this.navigator.WiredAdvanceTargetIndex;

        private bool bossEncounterReached => this.navigator.BossEncounterReached;

        private bool pendingPostVictoryReanchor => this.navigator.PendingPostVictoryReanchor;

        public bool RunActive => this.runActive;

        public int CurrentChainIndex => this.navigator.CurrentChainIndex;

        public RoomSceneLoader RoomLoader => this.roomLoader;

        private void OnEnable()
        {
            this.TrySubscribeRunEnded();
        }

        private void OnDisable()
        {
            this.UnsubscribeRunEnded();
        }

        private void Start()
        {
            this.ResolveDependencies();
            this.TrySubscribeRunEnded();
            if (this.beginOnStart)
            {
                _ = this.BeginRunAsync(this.defaultStarterKit);
                return;
            }

            // Hub boots with Gameplay additive — preload neighbors / west plug before Begin Run
            // so entrances are not open gaps into empty space.
            if ((this.preloadAhead > 0 || this.preloadHubWestGate)
                && TryFindStartHubLevelModule(out _, out _))
            {
                _ = this.EnsureChainPreparedAsync();
            }

            // Game start in Hub: meta-shop HUD chrome is available until the player begins a run.
            this.EnsureHubChrome().Publish(isAvailable: true);
        }

        public async Task BeginRunAsync(StarterKitDefinition starterKit)
        {
            if (this.beginInProgress || this.runActive)
            {
                return;
            }

            if (this.encounterChainDefinition == null)
            {
                Debug.LogError("[RunController] EncounterChainDefinition is not assigned.", this);
                return;
            }

            this.beginInProgress = true;
            try
            {
                this.ResolveDependencies();

                var kit = starterKit != null ? starterKit : this.defaultStarterKit;
                if (kit != null && this.runSession != null)
                {
                    this.runSession.BeginRun(kit);
                }

                this.runEndTracker?.Tracker?.ResetForNewRun();
                this.ApplyMetaUpgradesForNewRun();

                RunSceneLoader.EnsureGameplayLoadedAdditive();

                await this.EnsureChainPreparedAsync();
                if (this.roomLoader == null || this.chain == null)
                {
                    return;
                }

                this.navigator.ClearBossEncounterReached();
                this.runActive = true;
                this.EnsureHubChrome().Publish(isAvailable: false);

                await this.EnsurePreloadWindowAsync();
                await this.EnsureTrailingHubAfterBossIfNeededAsync();
                await this.EnsureTrailingHubEastGateAsync();
                this.WireAdvanceListener();

                Debug.Log($"[RunController] Run began at chain index {this.currentChainIndex}.");
            }
            finally
            {
                this.beginInProgress = false;
            }
        }

        public async Task RecoverFromDeathAsync()
        {
            this.UnwireAdvanceListener();
            if (this.roomLoader != null)
            {
                await this.roomLoader.UnloadAllAsync();
            }

            this.runActive = false;
            this.navigator.ResetForDeathRecovery();
            this.roomLoader = null;
            this.prepareTask = null;
            await RunSceneLoader.LoadHubAsync();
            this.EnsureHubChrome().Publish(isAvailable: true);
        }

        /// <summary>
        /// Registers the start Hub (if already loaded) and loads <see cref="preloadAhead"/> neighbors.
        /// Safe to call from Start and again from <see cref="BeginRunAsync"/> — reuses the same loader.
        /// </summary>
        private Task EnsureChainPreparedAsync()
        {
            if (this.prepareTask != null)
            {
                return this.prepareTask;
            }

            this.prepareTask = this.PrepareChainAndPreloadAsync();
            return this.prepareTask;
        }

        private async Task PrepareChainAndPreloadAsync()
        {
            if (this.encounterChainDefinition == null)
            {
                Debug.LogError("[RunController] EncounterChainDefinition is not assigned.", this);
                this.prepareTask = null;
                return;
            }

            if (this.roomLoader == null || this.chain == null)
            {
                this.navigator.Bind(new EncounterChain(this.encounterChainDefinition));
                this.roomLoader = new RoomSceneLoader();
                await this.RegisterStartHubIfPresentAsync();
            }

            await this.EnsureHubWestGateAsync();
            await this.EnsurePreloadWindowAsync();
            await this.EnsureTrailingHubEastGateAsync();
            this.WireAdvanceListener();
            Debug.Log(
                $"[RunController] Preload ready at hub index {this.currentChainIndex} " +
                $"(ahead={this.preloadAhead}, westGate={this.roomLoader.HasHubWestPlug}, " +
                $"eastGate={this.roomLoader.HasHubEastPlug}, loaded={this.roomLoader.LoadedCount}).");
        }

        private async Task EnsureHubWestGateAsync()
        {
            if (!this.preloadHubWestGate || this.roomLoader == null)
            {
                return;
            }

            if (!this.roomLoader.TryGet(this.chain.StartHubIndex, out var hub) || hub == null)
            {
                return;
            }

            var sceneName = string.IsNullOrEmpty(this.hubWestGateSceneName) ? "Gate" : this.hubWestGateSceneName;
            await this.roomLoader.EnsureHubWestPlugAsync(sceneName, hub);
        }

        private async Task RegisterStartHubIfPresentAsync()
        {
            if (TryFindStartHubLevelModule(out var hubModule, out var hubScene))
            {
                this.roomLoader.RegisterExisting(this.chain.StartHubIndex, hubScene, hubModule);
                return;
            }

            var entry = this.chain.GetSceneName(this.chain.StartHubIndex);
            await this.roomLoader.EnsureLoadedAsync(this.chain.StartHubIndex, entry, null);
        }

        private static bool TryFindStartHubLevelModule(out LevelModule module, out Scene scene)
        {
            module = null;
            scene = default;

            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var candidateScene = SceneManager.GetSceneAt(i);
                if (!candidateScene.isLoaded || candidateScene.name != RunSceneLoader.HubSceneName)
                {
                    continue;
                }

                var roots = candidateScene.GetRootGameObjects();
                for (var r = 0; r < roots.Length; r++)
                {
                    var root = roots[r];
                    if (root == null)
                    {
                        continue;
                    }

                    var found = root.GetComponent<LevelModule>() ?? root.GetComponentInChildren<LevelModule>(true);
                    if (found != null)
                    {
                        module = found;
                        scene = candidateScene;
                        return true;
                    }
                }
            }

            return false;
        }

        private async Task EnsurePreloadWindowAsync()
        {
            var previous = this.roomLoader.TryGet(this.currentChainIndex, out var currentModule)
                ? currentModule
                : null;

            for (var index = this.currentChainIndex + 1;
                 index <= this.currentChainIndex + this.preloadAhead && index < this.chain.Count;
                 index++)
            {
                if (this.roomLoader.TryGet(index, out _))
                {
                    if (this.roomLoader.TryGet(index, out var loaded))
                    {
                        previous = loaded;
                    }

                    continue;
                }

                var sceneName = this.chain.GetSceneName(index);
                var alignTo = index == this.currentChainIndex + 1 ? previous : this.roomLoader.TryGet(index - 1, out var prior) ? prior : previous;
                var loadedModule = await this.roomLoader.EnsureLoadedAsync(index, sceneName, alignTo);
                if (loadedModule != null)
                {
                    previous = loadedModule;
                }
            }

            await this.roomLoader.UnloadOutsideWindowAsync(this.currentChainIndex, this.keepBehind, this.preloadAhead);
        }

        private void LateUpdate()
        {
            // Catch Hub arrival if the player walked through during a preload await
            // (enter trigger missed because the listener was not wired yet).
            this.TryCatchUpTrailingHubArrival();
        }

        private void WireAdvanceListener()
        {
            this.UnwireAdvanceListener();
            var targetIndex = this.navigator.ComputeWireTargetIndex();
            if (targetIndex < 0)
            {
                return;
            }

            this.navigator.SetWireTarget(targetIndex);
            var roomType = this.chain.GetRoomType(targetIndex);

            if (roomType == RoomType.Gate && this.roomLoader.TryGetGate(targetIndex, out var gate))
            {
                this.wiredGate = gate;
                gate.SetThroatArmed(true);
                gate.PlayerPassedThroat += this.OnGatePlayerPassedThroat;

                // Player may already be inside the throat after a preload await — don't wait for re-enter.
                if (gate.IsPlayerInThroat())
                {
                    this.OnGatePlayerPassedThroat(gate);
                }

                return;
            }

            if (this.roomLoader.TryGetRoom(targetIndex, out var room))
            {
                this.wiredRoom = room;
                room.PlayerEntered += this.OnRoomPlayerEntered;

                // Same race for Horde/etc.: player can walk in while EnsurePreloadWindowAsync awaits.
                // Also treat "already past the Hub entrance" as arrival for trailing-Hub walkout.
                if (room.IsPlayerInside() || this.IsPlayerOnOrPastRoom(room))
                {
                    this.OnRoomPlayerEntered(room);
                }
            }
        }

        private void TryCatchUpTrailingHubArrival()
        {
            if (!this.navigator.IsTrailingHubCatchUpEligible()
                || this.reanchorInProgress
                || this.beginInProgress
                || this.roomLoader == null)
            {
                return;
            }

            var trailingHub = this.chain.TrailingHubIndex;
            if (!this.roomLoader.TryGet(trailingHub, out var hub) || hub == null)
            {
                return;
            }

            if (!this.IsPlayerOnOrPastHub(hub))
            {
                return;
            }

            _ = this.OnTrailingHubEnteredAsync();
        }

        private bool IsPlayerOnOrPastRoom(RoomModule room)
        {
            if (room == null || this.chain == null || !this.navigator.IsTrailingHubWireTarget())
            {
                return false;
            }

            var module = room.LevelModule;
            return module != null && this.IsPlayerOnOrPastHub(module);
        }

        private bool IsPlayerOnOrPastHub(LevelModule hub)
        {
            if (hub == null || !this.TryGetPlayerPosition(out var playerPos))
            {
                return false;
            }

            var previous = hub.PreviousCoupler;
            if (previous == null)
            {
                return false;
            }

            // Side-view: once the player crosses the Hub's west coupler they are on/past the Hub.
            return playerPos.x >= previous.Position.x;
        }

        private bool TryGetPlayerPosition(out Vector3 position)
        {
            if (this.playerRoot == null)
            {
                this.playerRoot = this.FindPlayerRoot();
            }

            if (this.playerRoot != null)
            {
                position = this.playerRoot.position;
                return true;
            }

            position = default;
            return false;
        }

        private Transform FindPlayerRoot()
        {
            var tagged = GameObject.FindGameObjectWithTag("Player");
            return tagged != null ? tagged.transform : null;
        }

        private void UnwireAdvanceListener()
        {
            if (this.wiredGate != null)
            {
                this.wiredGate.PlayerPassedThroat -= this.OnGatePlayerPassedThroat;
                this.wiredGate = null;
            }

            if (this.wiredRoom != null)
            {
                this.wiredRoom.PlayerEntered -= this.OnRoomPlayerEntered;
                this.wiredRoom = null;
            }

            this.navigator.ClearWireTarget();
        }

        private void OnGatePlayerPassedThroat(Gate gate)
        {
            if (this.wiredAdvanceTargetIndex < 0 || this.beginInProgress || this.reanchorInProgress)
            {
                return;
            }

            if (this.navigator.IsHubExitGateTarget() && !this.runActive)
            {
                _ = this.BeginNextRunFromHubGateAsync();
                return;
            }

            if (this.runActive || this.CanAdvanceDuringWalkout(this.wiredAdvanceTargetIndex))
            {
                _ = this.AdvanceToIndexAsync(this.wiredAdvanceTargetIndex);
            }
        }

        private void OnRoomPlayerEntered(RoomModule room)
        {
            if (this.wiredAdvanceTargetIndex < 0 || room == null || this.beginInProgress || this.reanchorInProgress)
            {
                return;
            }

            if (this.roomLoader.TryGetRoom(this.wiredAdvanceTargetIndex, out var targetRoom)
                && !ReferenceEquals(room, targetRoom))
            {
                return;
            }

            if (this.navigator.IsTrailingHubWireTarget())
            {
                _ = this.OnTrailingHubEnteredAsync();
                return;
            }

            if (this.runActive || this.CanAdvanceDuringWalkout(this.wiredAdvanceTargetIndex))
            {
                _ = this.AdvanceToIndexAsync(this.wiredAdvanceTargetIndex);
            }
        }

        private bool CanAdvanceDuringWalkout(int newIndex)
        {
            var tracker = this.runEndTracker != null ? this.runEndTracker.Tracker : null;
            var trackerHasEnded = tracker != null && tracker.HasEnded;
            return this.navigator.CanAdvanceDuringWalkout(newIndex, trackerHasEnded);
        }

        private async Task BeginNextRunFromHubGateAsync()
        {
            if (this.beginInProgress || this.runActive || this.wiredAdvanceTargetIndex < 0)
            {
                return;
            }

            this.beginInProgress = true;
            try
            {
                this.ResolveDependencies();

                var kit = this.defaultStarterKit;
                if (kit != null && this.runSession != null)
                {
                    this.runSession.BeginRun(kit);
                }

                this.runEndTracker?.Tracker?.ResetForNewRun();
                this.ApplyMetaUpgradesForNewRun();
                this.navigator.ClearBossEncounterReached();
                this.runActive = true;
                this.EnsureHubChrome().Publish(isAvailable: false);

                var gateIndex = this.wiredAdvanceTargetIndex;
                await this.AdvanceToIndexAsync(gateIndex);
                Debug.Log($"[RunController] New run began via Hub exit Gate at index {gateIndex}.");
            }
            finally
            {
                this.beginInProgress = false;
            }
        }

        private void ApplyMetaUpgradesForNewRun()
        {
            this.ResolveDependencies();

            if (this.runMetaBootstrap == null)
            {
                Debug.LogWarning(
                    "[RunController] RunMetaBootstrap missing — owned meta upgrades will not apply this run.",
                    this);
                return;
            }

            this.runMetaBootstrap.ApplyForNewRun();
        }

        private async Task AdvanceToIndexAsync(int newIndex)
        {
            var tracker = this.runEndTracker != null ? this.runEndTracker.Tracker : null;
            var trackerHasEnded = tracker != null && tracker.HasEnded;
            if (!this.navigator.TryValidateAdvance(newIndex, this.runActive, trackerHasEnded))
            {
                return;
            }

            this.UnwireAdvanceListener();
            this.navigator.CommitAdvance(newIndex);

            await this.EnsureTrailingHubAfterBossIfNeededAsync();
            await this.EnsurePreloadWindowAsync();
            await this.EnsureTrailingHubEastGateAsync();
            this.WireAdvanceListener();

            Debug.Log($"[RunController] Advanced to chain index {newIndex} ({this.chain.GetRoomType(newIndex)}).");
        }

        private async Task OnTrailingHubEnteredAsync()
        {
            if (this.reanchorInProgress)
            {
                return;
            }

            this.UnwireAdvanceListener();
            this.navigator.CommitAdvance(this.chain.TrailingHubIndex);
            this.runActive = false;

            var tracker = this.runEndTracker != null ? this.runEndTracker.Tracker : null;
            if (tracker != null && !tracker.HasEnded)
            {
                // Boss reward draft may still be open — re-anchor once victory ends.
                Debug.Log("[RunController] Entered trailing Hub before run end — waiting to re-anchor.");
                return;
            }

            Debug.Log("[RunController] Entered trailing Hub — re-anchoring chain for next run.");
            await this.ReanchorChainOnCurrentHubAsync();
        }

        private async Task ReanchorChainOnCurrentHubAsync()
        {
            if (this.reanchorInProgress)
            {
                return;
            }

            if (this.encounterChainDefinition == null || this.roomLoader == null || this.chain == null)
            {
                return;
            }

            if (!this.roomLoader.TryGet(this.currentChainIndex, out var hub) || hub == null)
            {
                Debug.LogError("[RunController] Cannot re-anchor — current Hub module missing.", this);
                return;
            }

            this.reanchorInProgress = true;
            try
            {
                this.UnwireAdvanceListener();
                await this.roomLoader.ReanchorKeepingModuleAsStartAsync(hub);

                this.navigator.Reanchor(this.encounterChainDefinition);
                this.runActive = false;
                this.prepareTask = Task.CompletedTask;

                await this.EnsureHubWestGateAsync();
                await this.EnsurePreloadWindowAsync();
                this.WireAdvanceListener();

                Debug.Log(
                    $"[RunController] Re-anchored encounter chain on Hub as index 0 " +
                    $"(ahead={this.preloadAhead}, westGate={this.roomLoader.HasHubWestPlug}, loaded={this.roomLoader.LoadedCount}).");

                // Post-victory Hub loop: chrome returns once the trailing Hub is the new start Hub.
                this.EnsureHubChrome().Publish(isAvailable: true);
            }
            finally
            {
                this.reanchorInProgress = false;
            }
        }

        private RunHubChromePublisher EnsureHubChrome()
        {
            if (this.hubChrome == null)
            {
                this.ResolveDependencies();
                this.hubChrome = new RunHubChromePublisher(this.signalBus);
            }

            return this.hubChrome;
        }

        /// <summary>
        /// Once the boss is reached, ensure the walkout path (e.g. Boss → Gate → Hub) is loaded
        /// and coupler-aligned in order — never snap Hub directly onto Boss when intermediates exist.
        /// </summary>
        private async Task EnsureTrailingHubAfterBossIfNeededAsync()
        {
            var bossIndex = this.chain.FindFirstIndex(RoomType.Boss);
            if (bossIndex < 0)
            {
                return;
            }

            var trailingHub = this.chain.TrailingHubIndex;
            if (this.currentChainIndex < bossIndex && !this.bossEncounterReached)
            {
                return;
            }

            if (!this.roomLoader.TryGet(bossIndex, out var previous) || previous == null)
            {
                return;
            }

            for (var index = bossIndex + 1; index <= trailingHub; index++)
            {
                if (this.roomLoader.TryGet(index, out var existing) && existing != null)
                {
                    previous = existing;
                    continue;
                }

                var sceneName = this.chain.GetSceneName(index);
                var loaded = await this.roomLoader.EnsureLoadedAsync(index, sceneName, previous);
                if (loaded == null)
                {
                    return;
                }

                previous = loaded;
            }
        }

        private async Task EnsureTrailingHubEastGateAsync()
        {
            if (!this.preloadTrailingHubEastGate || this.roomLoader == null || this.chain == null)
            {
                return;
            }

            // Between-run start Hub seals east via the real chain Gate at index 1.
            if (this.currentChainIndex == this.chain.StartHubIndex
                && this.roomLoader.TryGet(this.chain.StartHubIndex + 1, out _))
            {
                return;
            }

            var trailingHubIndex = this.chain.TrailingHubIndex;
            if (!this.roomLoader.TryGet(trailingHubIndex, out var hub) || hub == null)
            {
                return;
            }

            var sceneName = string.IsNullOrEmpty(this.hubWestGateSceneName) ? "Gate" : this.hubWestGateSceneName;
            await this.roomLoader.EnsureHubEastPlugAsync(sceneName, hub, trailingHubIndex);
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            this.runActive = false;
            Debug.Log($"[RunController] Run ended ({signal.Outcome}) — walkout/re-chain remains available.");

            if (signal.Outcome != RunOutcome.Victory || this.chain == null)
            {
                return;
            }

            this.navigator.OnRunEndedVictory();
            // Hub entry may have been missed during preload; catch up now that victory is final.
            this.TryCatchUpTrailingHubArrival();
        }

        private void TrySubscribeRunEnded()
        {
            if (this.subscribedToRunEnded)
            {
                return;
            }

            this.ResolveDependencies();
            if (this.signalBus == null)
            {
                return;
            }

            ((ISignalBus)this.signalBus).Subscribe<RunEndedSignal>(this.OnRunEnded);
            this.subscribedToRunEnded = true;
        }

        private void UnsubscribeRunEnded()
        {
            if (!this.subscribedToRunEnded || this.signalBus == null)
            {
                return;
            }

            ((ISignalBus)this.signalBus).Unsubscribe<RunEndedSignal>(this.OnRunEnded);
            this.subscribedToRunEnded = false;
        }

        private void ResolveDependencies()
        {
            GameplaySceneContext.TryGet(out var context);
            context?.ResolveMissingReferences();

            if (this.runSession == null)
            {
                this.runSession = context?.RunSession as RunSession
                    ?? ApplicationManager.Instance?.Service?.RunSession as RunSession;
            }

            if (this.runEndTracker == null)
            {
                this.runEndTracker = context?.RunEndTracker;
            }

            if (this.runMetaBootstrap == null)
            {
                this.runMetaBootstrap = context?.RunMetaBootstrap;
            }

            // Canonical bus is ApplicationService — never fall back to the tracker's serialized copy.
            if (this.signalBus == null)
            {
                this.signalBus = context?.SignalBus as ScriptableSignalBus
                    ?? ApplicationManager.Instance?.Service?.SignalBus as ScriptableSignalBus;
            }

            if (this.defaultStarterKit == null)
            {
                this.defaultStarterKit = Resources.Load<StarterKitDefinition>("DefaultStarterKit");
            }

            if (this.playerRoot == null)
            {
                this.playerRoot = context?.PlayerRoot ?? this.FindPlayerRoot();
            }
        }
    }
}
