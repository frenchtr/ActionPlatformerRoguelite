using System;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Hub;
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
    /// Process manager for a linear encounter chain with additive loads on <see cref="ModuleStreamer"/>.
    /// Lives on the persistent Gameplay scene (process entry). Leaving any Hub through the first Gate
    /// begins a run; boss clear ends it; trailing Hub re-anchors and recenters so loops continue forever.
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
        [Tooltip("When the start Hub is present, also load a Cap snapped onto the Hub's west (previous) coupler.")]
        private bool preloadHubWestGate = true;

        [SerializeField]
        [Tooltip("When the trailing Hub is loaded after the boss walkout, also load a Cap snapped onto the Hub's east (next) coupler.")]
        private bool preloadTrailingHubEastGate = true;

        [SerializeField]
        [Tooltip("Scene used for west/east Caps (typically Gate).")]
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
        private ModuleStreamer streamer;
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

        public bool RunActive => this.runActive;

        public int CurrentChainIndex => this.navigator.CurrentChainIndex;

        public ModuleStreamer Streamer => this.streamer;

        /// <summary>Alias for agent scripts / older call sites.</summary>
        public ModuleStreamer RoomLoader => this.streamer;

        private void OnEnable()
        {
            this.TrySubscribeRunEnded();
        }

        private void OnDisable()
        {
            this.UnsubscribeRunEnded();
        }

        private async void Start()
        {
            this.ResolveDependencies();
            this.TrySubscribeRunEnded();

            // Gameplay owns boot — ensure Hub is present before preparing the chain.
            await RunSceneLoader.EnsureHubLoadedAdditive();

            if (this.beginOnStart)
            {
                await this.BeginRunAsync(this.defaultStarterKit);
                return;
            }

            if (this.preloadAhead > 0 || this.preloadHubWestGate)
            {
                await this.EnsureChainPreparedAsync();
            }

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

                await RunSceneLoader.EnsureHubLoadedAdditive();

                await this.EnsureChainPreparedAsync();
                if (this.streamer == null || this.chain == null)
                {
                    return;
                }

                this.navigator.ClearBossEncounterReached();
                this.runActive = true;
                this.EnsureHubChrome().Publish(isAvailable: false);

                await this.EnsurePreloadWindowAsync();
                await this.EnsureTrailingHubAfterBossIfNeededAsync();
                await this.EnsureTrailingHubEastCapAsync();
                await this.WireAdvanceListenerAsync();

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
            if (this.streamer != null)
            {
                await this.streamer.UnloadAllAsync();
            }

            this.runActive = false;
            this.navigator.ResetForDeathRecovery();
            this.streamer = null;
            this.prepareTask = null;

            // Keep Gameplay alive; reload Hub additively under it.
            await RunSceneLoader.LoadHubAsync();
            this.prepareTask = null;
            await this.EnsureChainPreparedAsync();

            // Player stayed at the death pose under Gameplay — snap to Hub spawn and revive.
            this.PlacePlayerInHubAndRevive();
            this.EnsureHubChrome().Publish(isAvailable: true);
        }

        private void PlacePlayerInHubAndRevive()
        {
            this.ResolveDependencies();

            if (this.playerRoot == null)
            {
                this.playerRoot = this.FindPlayerRoot();
            }

            if (this.streamer != null
                && this.chain != null
                && this.streamer.TryGet(this.chain.StartHubIndex, out var hub)
                && hub != null)
            {
                HubPlayerPlacement.TryPlacePlayerAtHub(hub, this.playerRoot);
            }
            else
            {
                Debug.LogError("[RunController] Death recovery could not resolve Hub for player placement.", this);
            }

            GameplaySceneContext.TryGet(out var context);
            context?.PlayerHealth?.Health?.Reset();
            this.runEndTracker?.Tracker?.ResetForNewRun();
        }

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

            await RunSceneLoader.EnsureHubLoadedAdditive();

            if (this.streamer == null || this.chain == null)
            {
                this.navigator.Bind(new EncounterChain(this.encounterChainDefinition));
                this.streamer = new ModuleStreamer();
                await this.RegisterStartHubIfPresentAsync();
            }

            await this.EnsureWestCapAsync();
            await this.EnsurePreloadWindowAsync();
            await this.EnsureTrailingHubEastCapAsync();
            await this.WireAdvanceListenerAsync();
            Debug.Log(
                $"[RunController] Preload ready at hub index {this.currentChainIndex} " +
                $"(ahead={this.preloadAhead}, westCap={this.streamer.HasWestCap}, " +
                $"eastCap={this.streamer.HasEastCap}, loaded={this.streamer.LoadedCount}).");
        }

        private async Task EnsureWestCapAsync()
        {
            if (!this.preloadHubWestGate || this.streamer == null)
            {
                return;
            }

            if (!this.streamer.TryGet(this.chain.StartHubIndex, out var hub) || hub == null)
            {
                return;
            }

            var sceneName = string.IsNullOrEmpty(this.hubWestGateSceneName) ? "Gate" : this.hubWestGateSceneName;
            await this.streamer.EnsureWestCapAsync(sceneName, hub);
        }

        private async Task RegisterStartHubIfPresentAsync()
        {
            if (TryFindStartHubLevelModule(out var hubModule, out var hubScene))
            {
                this.streamer.RegisterExisting(this.chain.StartHubIndex, hubScene, hubModule);
                return;
            }

            var entry = this.chain.GetSceneName(this.chain.StartHubIndex);
            await this.streamer.EnsureLoadedAsync(this.chain.StartHubIndex, entry, null);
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
            var previous = this.streamer.TryGet(this.currentChainIndex, out var currentModule)
                ? currentModule
                : null;

            for (var index = this.currentChainIndex + 1;
                 index <= this.currentChainIndex + this.preloadAhead && index < this.chain.Count;
                 index++)
            {
                if (this.streamer.TryGet(index, out _))
                {
                    if (this.streamer.TryGet(index, out var loaded))
                    {
                        previous = loaded;
                    }

                    continue;
                }

                var sceneName = this.chain.GetSceneName(index);
                var alignTo = index == this.currentChainIndex + 1
                    ? previous
                    : this.streamer.TryGet(index - 1, out var prior)
                        ? prior
                        : previous;
                var loadedModule = await this.streamer.EnsureLoadedAsync(index, sceneName, alignTo);
                if (loadedModule != null)
                {
                    previous = loadedModule;
                }
            }

            await this.streamer.UnloadOutsideWindowAsync(this.currentChainIndex, this.keepBehind, this.preloadAhead);

            // Start Hub with a real east Gate no longer needs an east Cap.
            if (this.currentChainIndex == this.chain.StartHubIndex
                && this.streamer.TryGet(this.chain.StartHubIndex + 1, out _))
            {
                await this.streamer.UnloadEastCapAsync();
            }
        }

        private async Task WireAdvanceListenerAsync()
        {
            this.UnwireAdvanceListener();
            var targetIndex = this.navigator.ComputeWireTargetIndex();
            if (targetIndex < 0)
            {
                return;
            }

            // Load-gate: do not arm the seam until the target (and preload window) is ready.
            var ready = await this.EnsureSeamTargetReadyAsync(targetIndex);
            if (!ready)
            {
                Debug.LogWarning(
                    $"[RunController] Seam target index {targetIndex} not ready — throat remains disarmed.",
                    this);
                return;
            }

            this.navigator.SetWireTarget(targetIndex);
            var roomType = this.chain.GetRoomType(targetIndex);

            if (roomType == RoomType.Gate && this.streamer.TryGetGate(targetIndex, out var gate))
            {
                this.wiredGate = gate;
                gate.SetThroatArmed(true);
                gate.PlayerPassedThroat += this.OnGatePlayerPassedThroat;

                if (gate.IsPlayerInThroat())
                {
                    this.OnGatePlayerPassedThroat(gate);
                }

                return;
            }

            if (this.streamer.TryGetRoom(targetIndex, out var room))
            {
                this.wiredRoom = room;
                room.PlayerEntered += this.OnRoomPlayerEntered;

                if (room.IsPlayerInside())
                {
                    this.OnRoomPlayerEntered(room);
                }
            }
        }

        private async Task<bool> EnsureSeamTargetReadyAsync(int targetIndex)
        {
            if (this.streamer == null || this.chain == null)
            {
                return false;
            }

            if (this.streamer.TryGet(targetIndex, out var existing) && existing != null)
            {
                return true;
            }

            LevelModule previous = null;
            if (targetIndex > 0)
            {
                this.streamer.TryGet(targetIndex - 1, out previous);
            }

            if (previous == null && !this.streamer.TryGet(this.currentChainIndex, out previous))
            {
                return false;
            }

            var sceneName = this.chain.GetSceneName(targetIndex);
            var loaded = await this.streamer.EnsureLoadedAsync(targetIndex, sceneName, previous);
            return loaded != null;
        }

        private void UnwireAdvanceListener()
        {
            if (this.wiredGate != null)
            {
                this.wiredGate.SetThroatArmed(false);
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

            gate?.EngageAirlock();

            // Passing a Gate wakes the next module's inhabitants (still dormant from prefetch).
            this.UnlockInhabitantsPastGate(gate, this.wiredAdvanceTargetIndex);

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

            if (this.streamer.TryGetRoom(this.wiredAdvanceTargetIndex, out var targetRoom)
                && !ReferenceEquals(room, targetRoom))
            {
                return;
            }

            // Rooms wired directly (no Gate seam) still unlock on enter.
            room.UnlockInhabitants();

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

        /// <summary>
        /// Unlocks dormant encounters in the module east of the Gate the player just passed.
        /// </summary>
        private void UnlockInhabitantsPastGate(Gate gate, int gateIndex)
        {
            LevelModule nextModule = null;
            if (gate != null && gate.LevelModule != null)
            {
                nextModule = gate.LevelModule.LinkedNext;
            }

            if (nextModule == null && this.streamer != null)
            {
                this.streamer.TryGet(gateIndex + 1, out nextModule);
            }

            if (nextModule == null)
            {
                return;
            }

            var room = nextModule.GetComponent<RoomModule>()
                       ?? nextModule.GetComponentInChildren<RoomModule>(true);
            if (room != null)
            {
                room.UnlockInhabitants();
                return;
            }

            // Boss / content without a Room shell — wake any IDormantEncounter under the module.
            RoomDormancy.WakeEncounters(nextModule);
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
            await this.EnsureTrailingHubEastCapAsync();
            await this.WireAdvanceListenerAsync();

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

            if (this.encounterChainDefinition == null || this.streamer == null || this.chain == null)
            {
                return;
            }

            if (!this.streamer.TryGet(this.currentChainIndex, out var hub) || hub == null)
            {
                Debug.LogError("[RunController] Cannot re-anchor — current Hub module missing.", this);
                return;
            }

            this.reanchorInProgress = true;
            try
            {
                this.UnwireAdvanceListener();
                await this.streamer.ReanchorKeepingModuleAsStartAsync(hub);

                if (this.playerRoot == null)
                {
                    this.playerRoot = this.FindPlayerRoot();
                }

                this.streamer.RecenterHubToOrigin(hub, this.playerRoot);

                this.navigator.Reanchor(this.encounterChainDefinition);
                this.runActive = false;
                this.prepareTask = Task.CompletedTask;

                await this.EnsureWestCapAsync();
                await this.EnsurePreloadWindowAsync();
                await this.WireAdvanceListenerAsync();

                Debug.Log(
                    $"[RunController] Re-anchored encounter chain on Hub as index 0 " +
                    $"(ahead={this.preloadAhead}, westCap={this.streamer.HasWestCap}, loaded={this.streamer.LoadedCount}).");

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

            if (!this.streamer.TryGet(bossIndex, out var previous) || previous == null)
            {
                return;
            }

            for (var index = bossIndex + 1; index <= trailingHub; index++)
            {
                if (this.streamer.TryGet(index, out var existing) && existing != null)
                {
                    previous = existing;
                    continue;
                }

                var sceneName = this.chain.GetSceneName(index);
                var loaded = await this.streamer.EnsureLoadedAsync(index, sceneName, previous);
                if (loaded == null)
                {
                    return;
                }

                previous = loaded;
            }
        }

        private async Task EnsureTrailingHubEastCapAsync()
        {
            if (!this.preloadTrailingHubEastGate || this.streamer == null || this.chain == null)
            {
                return;
            }

            // Between-run start Hub seals east via the real chain Gate at index 1.
            if (this.currentChainIndex == this.chain.StartHubIndex
                && this.streamer.TryGet(this.chain.StartHubIndex + 1, out _))
            {
                await this.streamer.UnloadEastCapAsync();
                return;
            }

            var trailingHubIndex = this.chain.TrailingHubIndex;
            if (!this.streamer.TryGet(trailingHubIndex, out var hub) || hub == null)
            {
                return;
            }

            var sceneName = string.IsNullOrEmpty(this.hubWestGateSceneName) ? "Gate" : this.hubWestGateSceneName;
            await this.streamer.EnsureEastCapAsync(sceneName, hub, trailingHubIndex);
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            this.runActive = false;
            Debug.Log($"[RunController] Run ended ({signal.Outcome}) — walkout/re-chain remains available.");

            if (signal.Outcome != RunOutcome.Victory || this.chain == null || this.streamer == null)
            {
                return;
            }

            this.navigator.OnRunEndedVictory();

            // If the player is already inside the trailing Hub when victory finalizes, re-anchor now.
            var trailingHub = this.chain.TrailingHubIndex;
            if (this.navigator.IsTrailingHubWireTarget()
                && this.streamer.TryGetRoom(trailingHub, out var room)
                && room != null
                && room.IsPlayerInside())
            {
                _ = this.OnTrailingHubEnteredAsync();
            }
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

        private Transform FindPlayerRoot()
        {
            var tagged = GameObject.FindGameObjectWithTag("Player");
            return tagged != null ? tagged.transform : null;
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
