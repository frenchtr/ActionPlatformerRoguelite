using System;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.CombatImpact;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Plain run lifecycle orchestrator: session/meta/tracker, chain advance, hub chrome,
    /// and composition of window / seam / death / rebase collaborators.
    /// </summary>
    public sealed class RunDriver : IRunLifecycle
    {
        private readonly EncounterChainNavigator navigator;
        private readonly EncounterWindowCoordinator window;
        private readonly ChainSeamCoordinator seam;
        private readonly EncounterChainGenerator chainGenerator;
        private readonly RestoreHubOnDeathFlow restoreOnDeath;
        private readonly RebaseChainOnHubFlow rebaseOnHub;
        private readonly Action resolveDependencies;

        private RunHubChromePublisher hubChrome;
        private bool runActive;
        private bool beginInProgress;
        private bool reanchorInProgress;
        private bool subscribedToRunEnded;
        private bool subscribedToRoomCleared;
        private HardStretchReliefSettings reliefSettings = HardStretchReliefSettings.Default;

        private EncounterChainDefinition fallbackEncounterChainDefinition;
        private RunSession runSession;
        private StarterKitDefinition defaultStarterKit;
        private Transform playerRoot;
        private RunEndTrackerBehaviour runEndTracker;
        private RunMetaBootstrap runMetaBootstrap;
        private ScriptableSignalBus signalBus;
        private bool beginOnStart;

        public RunDriver(Action resolveDependencies)
        {
            this.resolveDependencies = resolveDependencies
                ?? throw new ArgumentNullException(nameof(resolveDependencies));

            this.navigator = new EncounterChainNavigator();
            this.window = new EncounterWindowCoordinator(this.navigator);
            this.chainGenerator = new EncounterChainGenerator();
            this.seam = new ChainSeamCoordinator(
                this.navigator,
                () => this.window.Streamer,
                () => this.beginInProgress,
                () => this.reanchorInProgress,
                () => this.window.StreamingEpoch);

            this.seam.GatePassedAfterUnlock = this.OnGatePassedAfterUnlock;
            this.seam.RoomEnteredAfterUnlock = this.OnRoomEnteredAfterUnlock;
            this.seam.BeforeInhabitantsUnlock = this.NoteThreatForModule;

            this.restoreOnDeath = new RestoreHubOnDeathFlow(
                this.navigator,
                this.window,
                this.seam,
                () => this.playerRoot,
                value => this.playerRoot = value,
                () => this.runEndTracker,
                this.EnsureHubChrome,
                this.resolveDependencies,
                this.EnsureChainPreparedAndWiredAsync,
                value => this.runActive = value,
                this.PrepareNextRunChain);

            this.rebaseOnHub = new RebaseChainOnHubFlow(
                this.navigator,
                this.window,
                this.seam,
                () => this.playerRoot,
                value => this.playerRoot = value,
                () => this.runEndTracker,
                this.EnsureHubChrome,
                value => this.runActive = value,
                () => this.reanchorInProgress,
                value => this.reanchorInProgress = value,
                this.PrepareNextRunChain);
        }

        /// <summary>
        /// Optional future director. Null uses designer recipe weights only.
        /// </summary>
        public IRoomSequenceWeightDirector WeightDirector
        {
            get => this.chainGenerator.Director;
            set => this.chainGenerator.Director = value;
        }

        public bool RunActive => this.runActive;

        public bool EndlessActive { get; private set; }

        public float CurrentEnemyStatMultiplier
        {
            get
            {
                var scale = this.chainGenerator.Recipe != null
                    ? this.chainGenerator.Recipe.EnemyStatScalePerRoom
                    : 0.04f;
                var rooms = EncounterProgress.CountEncounterRoomsReached(
                    this.navigator.Chain,
                    this.navigator.CurrentChainIndex);
                return EncounterStatScale.ForSpawn(this.EndlessActive, rooms, scale);
            }
        }

        public int CurrentChainIndex => this.navigator.CurrentChainIndex;

        public ModuleStreamer Streamer => this.window.Streamer;

        public EncounterChainNavigator Navigator => this.navigator;

        public EncounterChainDefinition EncounterChainDefinition => this.window.EncounterChainDefinition;

        public RunRoomSequenceRecipe RoomSequenceRecipe => this.chainGenerator.Recipe;

        public EncounterWindowCoordinator Window => this.window;

        public HardStretchReliefSettings ReliefSettings
        {
            get => this.reliefSettings;
            set => this.reliefSettings = value;
        }

        public void Configure(
            EncounterChainDefinition encounterChainDefinition,
            RunRoomSequenceRecipe roomSequenceRecipe,
            int keepBehind,
            int preloadAhead,
            bool preloadHubWestGate,
            bool preloadTrailingHubEastGate,
            string hubWestGateSceneName,
            bool beginOnStart,
            RunSession runSession,
            StarterKitDefinition defaultStarterKit,
            Transform playerRoot,
            RunEndTrackerBehaviour runEndTracker,
            RunMetaBootstrap runMetaBootstrap,
            ScriptableSignalBus signalBus)
        {
            this.fallbackEncounterChainDefinition = encounterChainDefinition;
            this.chainGenerator.Recipe = roomSequenceRecipe;
            this.window.KeepBehind = keepBehind;
            this.window.PreloadAhead = preloadAhead;
            this.window.PreloadHubWestGate = preloadHubWestGate;
            this.window.PreloadTrailingHubEastGate = preloadTrailingHubEastGate;
            this.window.HubWestGateSceneName = hubWestGateSceneName;
            this.beginOnStart = beginOnStart;
            this.runSession = runSession;
            this.defaultStarterKit = defaultStarterKit;
            this.playerRoot = playerRoot;
            this.runEndTracker = runEndTracker;
            this.runMetaBootstrap = runMetaBootstrap;

            if (!ReferenceEquals(this.signalBus, signalBus))
            {
                this.signalBus = signalBus;
                this.hubChrome = null;
            }

            // Prefer recipe-generated chains; fall back to the legacy serialized definition.
            if (roomSequenceRecipe == null)
            {
                this.window.EncounterChainDefinition = encounterChainDefinition;
            }
        }

        public void UpdateResolvedDependencies(
            RunSession runSession,
            StarterKitDefinition defaultStarterKit,
            Transform playerRoot,
            RunEndTrackerBehaviour runEndTracker,
            RunMetaBootstrap runMetaBootstrap,
            ScriptableSignalBus signalBus)
        {
            this.runSession = runSession;
            this.defaultStarterKit = defaultStarterKit;
            this.playerRoot = playerRoot;
            this.runEndTracker = runEndTracker;
            this.runMetaBootstrap = runMetaBootstrap;
            this.signalBus = signalBus;
        }

        public void OnEnable()
        {
            this.TrySubscribeRunEnded();
            this.TrySubscribeRoomCleared();
        }

        public void OnDisable()
        {
            this.UnsubscribeRunEnded();
            this.UnsubscribeRoomCleared();
        }

        public async Task StartAsync()
        {
            this.resolveDependencies();
            this.TrySubscribeRunEnded();
            this.TrySubscribeRoomCleared();

            // Gameplay owns boot — ensure Hub is present before preparing the chain.
            await RunSceneLoader.EnsureHubLoadedAdditive();

            this.PrepareNextRunChain();

            if (this.beginOnStart)
            {
                await this.BeginRunAsync(this.defaultStarterKit);
                return;
            }

            if (this.window.PreloadAhead > 0 || this.window.PreloadHubWestGate)
            {
                await this.EnsureChainPreparedAndWiredAsync();
            }

            this.EnsureHubChrome().Publish(isAvailable: true);
        }

        private void BeginSession(StarterKitDefinition kit)
        {
            if (kit == null || this.runSession == null)
            {
                return;
            }

            this.runSession.BeginRun(kit, this.ResolveEquippedStartingWeaponId());
            var equipped = this.runMetaBootstrap != null
                ? this.runMetaBootstrap.EquippedSignatureAbilityId
                : SignatureAbilityIds.Pulse;
            this.runSession.SetAbilityId(equipped);
        }

        private string ResolveEquippedStartingWeaponId()
        {
            var progression = this.runMetaBootstrap != null
                ? this.runMetaBootstrap.MetaProgression
                : null;
            if (progression == null)
            {
                return null;
            }

            var id = progression.EquippedStartingWeaponId;
            return string.IsNullOrEmpty(id) ? null : id;
        }

        public async Task BeginRunAsync(StarterKitDefinition starterKit)
        {
            if (this.beginInProgress || this.runActive)
            {
                return;
            }

            var epoch = this.window.StreamingEpoch;

            if (this.NeedsGeneratedChainRebuild())
            {
                this.PrepareNextRunChain();
                this.window.ClearStreamer();
                this.navigator.ClearChain();
            }
            else if (this.window.EncounterChainDefinition == null)
            {
                this.PrepareNextRunChain();
            }

            if (this.window.EncounterChainDefinition == null)
            {
                Debug.LogError("[RunDriver] EncounterChainDefinition is not assigned.");
                return;
            }

            this.beginInProgress = true;
            try
            {
                this.resolveDependencies();

                this.BeginSession(starterKit != null ? starterKit : this.defaultStarterKit);

                HordeBudgetPace.ApplyWallet(EncounterBudgetHost.Shared);
                this.ClearEndlessState();
                this.runEndTracker?.Tracker?.ResetForNewRun();
                this.ApplyMetaUpgradesForNewRun();

                await RunSceneLoader.EnsureHubLoadedAdditive();
                if (!this.window.IsStreamingCurrent(epoch))
                {
                    return;
                }

                await this.window.EnsurePreparedAsync();
                if (!this.window.IsStreamingCurrent(epoch)
                    || this.window.Streamer == null
                    || this.navigator.Chain == null)
                {
                    return;
                }

                this.navigator.ClearBossEncounterReached();
                this.runActive = true;
                this.EnsureHubChrome().Publish(isAvailable: false);

                await this.window.EnsurePreloadWindowAsync();
                if (!this.window.IsStreamingCurrent(epoch))
                {
                    return;
                }

                await this.window.EnsureTrailingHubAfterBossIfNeededAsync();
                if (!this.window.IsStreamingCurrent(epoch))
                {
                    return;
                }

                await this.window.EnsureTrailingHubEastCapAsync();
                if (!this.window.IsStreamingCurrent(epoch))
                {
                    return;
                }

                await this.seam.WireAdvanceListenerAsync(epoch);

                Debug.Log(
                    $"[RunDriver] Run began at chain index {this.navigator.CurrentChainIndex} " +
                    $"(entries={this.navigator.Chain.Count}, " +
                    $"recipe={(this.chainGenerator.Recipe != null ? this.chainGenerator.Recipe.name : "none")}).");
            }
            finally
            {
                this.beginInProgress = false;
            }
        }

        public Task RecoverFromDeathAsync()
        {
            return this.restoreOnDeath.ExecuteAsync();
        }

        /// <summary>
        /// Clears the in-run session and experience, unloads the generated rooms, then restores the Hub.
        /// Skips <see cref="RunEndedSignal"/> so the run summary stays closed, and skips the meta payout.
        /// </summary>
        public Task ReturnHomeAsync()
        {
            this.resolveDependencies();
            this.ClearEndlessState();
            RunAbandonment.ClearWithoutPayout(this.runSession, this.runEndTracker?.Tracker);
            return this.restoreOnDeath.ExecuteAsync();
        }

        private async Task EnsureChainPreparedAndWiredAsync()
        {
            var epoch = this.window.StreamingEpoch;
            await this.window.EnsurePreparedAsync();
            if (!this.window.IsStreamingCurrent(epoch))
            {
                return;
            }

            await this.seam.WireAdvanceListenerAsync(epoch);
        }

        private void PrepareNextRunChain()
        {
            RunThreat.Reset();
            HordeBudgetPace.Reset();
            HordeBudgetPace.ApplyWallet(EncounterBudgetHost.Shared);
            if (this.chainGenerator.Director == null)
            {
                this.chainGenerator.Director = new RunDepthWeightDirector();
            }

            if (this.chainGenerator.Recipe != null)
            {
                this.window.EncounterChainDefinition = this.chainGenerator.Regenerate();
                return;
            }

            Debug.LogError(
                "[RunDriver] RunRoomSequenceRecipe is missing on RunController — " +
                "falling back to the legacy fixed EncounterChainDefinition. " +
                "Assign DefaultRunRoomSequenceRecipe (or Resources/DefaultRunRoomSequenceRecipe) for random 30-room runs.");

            if (this.window.EncounterChainDefinition == null)
            {
                this.window.EncounterChainDefinition = this.fallbackEncounterChainDefinition;
            }
        }

        private bool NeedsGeneratedChainRebuild()
        {
            var recipe = this.chainGenerator.Recipe;
            if (recipe == null)
            {
                return false;
            }

            var expected = EncounterChainGenerator.ExpectedEntryCount(recipe.MidRoomCount);
            var definitionCount = this.window.EncounterChainDefinition != null
                ? this.window.EncounterChainDefinition.Count
                : 0;
            var chainCount = this.navigator.Chain != null ? this.navigator.Chain.Count : 0;
            return definitionCount != expected || (chainCount > 0 && chainCount != expected);
        }

        private void NoteThreatForModule(int chainIndex, LevelModule module)
        {
            var chain = this.navigator.Chain;
            if (chain == null || module == null)
            {
                return;
            }

            var expected = RunThreatCurve.ExpectedCombatRooms(this.chainGenerator.Recipe, chain);
            if (!RunThreat.TryApplyForEntry(chain, chainIndex, expected))
            {
                return;
            }

            var stamp = module.GetComponent<RunThreatRoomStamp>();
            if (stamp == null)
            {
                stamp = module.gameObject.AddComponent<RunThreatRoomStamp>();
            }

            stamp.Set(RunThreat.HealthMultiplier, RunThreat.DamageMultiplier);
        }

        private void OnGatePassedAfterUnlock()
        {
            if (this.navigator.IsHubExitGateTarget() && !this.runActive)
            {
                _ = this.BeginNextRunFromHubGateAsync();
                return;
            }

            if (this.runActive || this.CanAdvanceDuringWalkout(this.navigator.WiredAdvanceTargetIndex))
            {
                _ = this.AdvanceToIndexAsync(this.navigator.WiredAdvanceTargetIndex);
            }
        }

        private void OnRoomEnteredAfterUnlock()
        {
            if (this.navigator.IsTrailingHubWireTarget())
            {
                _ = this.rebaseOnHub.OnTrailingHubEnteredAsync();
                return;
            }

            if (this.runActive || this.CanAdvanceDuringWalkout(this.navigator.WiredAdvanceTargetIndex))
            {
                _ = this.AdvanceToIndexAsync(this.navigator.WiredAdvanceTargetIndex);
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
            if (this.beginInProgress || this.runActive || this.navigator.WiredAdvanceTargetIndex < 0)
            {
                return;
            }

            var epoch = this.window.StreamingEpoch;
            this.beginInProgress = true;
            try
            {
                this.resolveDependencies();

                this.BeginSession(this.defaultStarterKit);

                HordeBudgetPace.ApplyWallet(EncounterBudgetHost.Shared);
                this.ClearEndlessState();
                this.runEndTracker?.Tracker?.ResetForNewRun();
                this.ApplyMetaUpgradesForNewRun();
                if (!this.window.IsStreamingCurrent(epoch))
                {
                    return;
                }

                this.navigator.ClearBossEncounterReached();
                this.runActive = true;
                this.EnsureHubChrome().Publish(isAvailable: false);

                var gateIndex = this.navigator.WiredAdvanceTargetIndex;
                await this.AdvanceToIndexAsync(gateIndex);
                Debug.Log($"[RunDriver] New run began via Hub exit Gate at index {gateIndex}.");
            }
            finally
            {
                this.beginInProgress = false;
            }
        }

        private void ApplyMetaUpgradesForNewRun()
        {
            this.resolveDependencies();

            // Belt-and-suspenders with RunEnded: drop deferred drafts before reseeding the player.
            UnityEngine.Object
                .FindAnyObjectByType<RunUiCoordinator>(FindObjectsInactive.Include)
                ?.ClearForNewRun();

            if (this.runMetaBootstrap == null)
            {
                Debug.LogWarning(
                    "[RunDriver] RunMetaBootstrap missing — owned meta upgrades will not apply this run.");
                return;
            }

            this.runMetaBootstrap.ApplyForNewRun();
        }

        private async Task AdvanceToIndexAsync(int newIndex)
        {
            var epoch = this.window.StreamingEpoch;
            var tracker = this.runEndTracker != null ? this.runEndTracker.Tracker : null;
            var trackerHasEnded = tracker != null && tracker.HasEnded;
            if (!this.navigator.TryValidateAdvance(newIndex, this.runActive, trackerHasEnded)
                || !this.window.IsStreamingCurrent(epoch))
            {
                return;
            }

            this.seam.UnwireAdvanceListener();
            this.navigator.CommitAdvance(newIndex);

            await this.window.EnsureTrailingHubAfterBossIfNeededAsync();
            if (!this.window.IsStreamingCurrent(epoch))
            {
                return;
            }

            await this.window.EnsurePreloadWindowAsync();
            if (!this.window.IsStreamingCurrent(epoch))
            {
                return;
            }

            await this.window.EnsureTrailingHubEastCapAsync();
            if (!this.window.IsStreamingCurrent(epoch))
            {
                return;
            }

            await this.seam.WireAdvanceListenerAsync(epoch);

            Debug.Log(
                $"[RunDriver] Advanced to chain index {newIndex} ({this.navigator.Chain.GetRoomType(newIndex)}).");
        }

        /// <summary>
        /// Re-arms the next seam after Crossroads promotes a suspended branch candidate.
        /// PortalGate advance can miss the Shop/Elite/Horde slot while it was still suspended.
        /// </summary>
        public async Task RewireSeamAsync()
        {
            var epoch = this.window.StreamingEpoch;
            await this.window.EnsurePreloadWindowAsync();
            if (!this.window.IsStreamingCurrent(epoch))
            {
                return;
            }

            await this.window.EnsureTrailingHubEastCapAsync();
            if (!this.window.IsStreamingCurrent(epoch))
            {
                return;
            }

            await this.seam.WireAdvanceListenerAsync(epoch);
            Debug.Log(
                $"[RunDriver] Seam rewired after branch commit " +
                $"(current={this.navigator.CurrentChainIndex}, wire={this.navigator.WiredAdvanceTargetIndex}).");
        }

        private RunHubChromePublisher EnsureHubChrome()
        {
            if (this.hubChrome == null)
            {
                this.resolveDependencies();
                this.hubChrome = new RunHubChromePublisher(this.signalBus);
            }

            return this.hubChrome;
        }

        public async Task ContinueEndlessAsync()
        {
            this.resolveDependencies();
            var chain = this.navigator.Chain;
            if (chain == null || this.chainGenerator.Recipe == null || this.window.Streamer == null)
            {
                Debug.LogError("[RunDriver] Cannot continue endless — chain, recipe, or streamer is missing.");
                return;
            }

            var bossIndex = this.BossIndexAtOrBeforeCursor();
            if (bossIndex < 0)
            {
                Debug.LogError("[RunDriver] Cannot continue endless — no boss at or behind the cursor.");
                return;
            }

            // The exit gate is already in the chain for the scripted boss and for
            // every endless boss. Keep it loaded and continue with a room, so the
            // gate the player is looking at does not unload and pop back in.
            var keepExitGate = bossIndex + 1 < chain.Count
                && chain.GetRoomType(bossIndex + 1) == RoomType.Gate;
            var keepThrough = keepExitGate ? bossIndex + 1 : bossIndex;

            var epoch = this.window.StreamingEpoch;
            this.EndlessActive = true;
            this.window.SuppressTrailingHubPreload = true;
            this.seam.UnwireAdvanceListener();

            await this.window.UnloadAfterIndexAsync(keepThrough);
            if (!this.window.IsStreamingCurrent(epoch))
            {
                return;
            }

            if (!this.chainGenerator.AppendEndlessSegment(keepThrough))
            {
                Debug.LogError("[RunDriver] Failed to append an endless segment.");
                return;
            }

            // The first new room and the gate on its east side. That gate has to
            // be linked before the player can walk into the room, or an event
            // (and any other first room) dead-ends at the open edge.
            this.window.HoldPreloadThroughIndex = keepThrough + (keepExitGate ? 2 : 3);

            await this.window.EnsurePreloadWindowAsync();
            if (!this.window.IsStreamingCurrent(epoch))
            {
                return;
            }

            await this.seam.WireAdvanceListenerAsync(epoch);
            Debug.Log(
                $"[RunDriver] Endless continued from boss index {keepThrough} " +
                $"(entries={this.navigator.Chain.Count}).");
        }

        private int BossIndexAtOrBeforeCursor()
        {
            var chain = this.navigator.Chain;
            if (chain == null)
            {
                return -1;
            }

            var cursor = this.navigator.CurrentChainIndex;
            if (cursor >= 0
                && cursor < chain.Count
                && chain.GetRoomType(cursor) == RoomType.Boss)
            {
                return cursor;
            }

            for (var i = Mathf.Min(cursor, chain.Count - 1); i >= 0; i--)
            {
                if (chain.GetRoomType(i) == RoomType.Boss)
                {
                    return i;
                }
            }

            return -1;
        }

        private void ClearEndlessState()
        {
            this.EndlessActive = false;
            this.window.SuppressTrailingHubPreload = false;
            this.window.HoldPreloadThroughIndex = -1;
            if (this.signalBus != null)
            {
                ((ISignalBus)this.signalBus).Publish(new RunCycleResetSignal());
            }
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            this.ClearEndlessState();
            this.runActive = false;
            Debug.Log($"[RunDriver] Run ended ({signal.Outcome}) — walkout/re-chain remains available.");

            if (signal.Outcome != RunOutcome.Victory
                || this.navigator.Chain == null
                || this.window.Streamer == null)
            {
                return;
            }

            this.navigator.OnRunEndedVictory();

            // If the player is already inside the trailing Hub when victory finalizes, re-anchor now.
            // Early enter unwires the seam before HasEnded, so catch-up must not require the wire target.
            var trailingHub = this.navigator.Chain.TrailingHubIndex;
            var playerInTrailingHub = this.window.Streamer.TryGetRoom(trailingHub, out var room)
                && room != null
                && room.IsPlayerInside();

            if (RebaseChainOnHubFlow.ShouldResumeAfterVictory(this.navigator, playerInTrailingHub))
            {
                _ = this.rebaseOnHub.OnTrailingHubEnteredAsync();
            }
        }

        private void OnRoomCleared(RoomClearedSignal signal)
        {
            if (!this.runActive || !this.ClearMatchesCurrentRoom(signal))
            {
                return;
            }

            if (!this.TryPlanRelief(out var chainIndex, out var roomType, out var sceneName))
            {
                return;
            }

            if (!this.window.CanReplaceModule(chainIndex))
            {
                return;
            }

            var definition = this.window.EncounterChainDefinition;
            if (definition == null
                || !ReferenceEquals(definition, this.chainGenerator.RuntimeDefinition)
                || !definition.TrySetEntry(chainIndex, new EncounterChainEntry(sceneName, roomType)))
            {
                return;
            }

            Debug.Log(
                $"[RunDriver] Hard stretch relief retargeted chain index {chainIndex} to {roomType} ({sceneName}).");
            _ = this.window.ReplaceLoadedModuleAsync(chainIndex, sceneName);
        }

        private bool TryPlanRelief(out int chainIndex, out RoomType roomType, out string sceneName)
        {
            chainIndex = -1;
            roomType = default;
            sceneName = null;

            if (this.chainGenerator.Recipe == null || !this.chainGenerator.HasRunSeed)
            {
                return false;
            }

            var chain = this.navigator.Chain;
            if (chain == null)
            {
                return false;
            }

            if (!this.TryReadHealthFraction(out var healthFraction))
            {
                return false;
            }

            return NextRoomReliefPlanner.TryPlanFromChain(
                chain,
                this.navigator.CurrentChainIndex,
                healthFraction,
                this.reliefSettings,
                this.chainGenerator.Recipe,
                this.chainGenerator.RunSeed,
                out chainIndex,
                out roomType,
                out sceneName);
        }

        private bool ClearMatchesCurrentRoom(RoomClearedSignal signal)
        {
            if (string.IsNullOrEmpty(signal.RoomId))
            {
                return true;
            }

            var index = this.navigator.CurrentChainIndex;
            if (this.window.Streamer != null
                && this.window.Streamer.TryGetRoom(index, out var room)
                && room != null
                && !string.IsNullOrEmpty(room.RoomId))
            {
                return string.Equals(room.RoomId, signal.RoomId, StringComparison.Ordinal);
            }

            var chain = this.navigator.Chain;
            if (chain == null || index < 0 || index >= chain.Count)
            {
                return false;
            }

            return string.Equals(chain.GetSceneName(index), signal.RoomId, StringComparison.Ordinal);
        }

        private bool TryReadHealthFraction(out float fraction)
        {
            fraction = 1f;
            if (this.playerRoot == null)
            {
                return false;
            }

            var hasHealth = this.playerRoot.GetComponent<IHasHealth>()
                ?? this.playerRoot.GetComponentInChildren<IHasHealth>(true);
            var health = hasHealth?.Health;
            if (health?.Maximum == null || health.Maximum.Value <= 0f)
            {
                return false;
            }

            fraction = Mathf.Clamp01(health.GetPercentage());
            return true;
        }

        private void TrySubscribeRoomCleared()
        {
            if (this.subscribedToRoomCleared)
            {
                return;
            }

            this.resolveDependencies();
            if (this.signalBus == null)
            {
                return;
            }

            ((ISignalBus)this.signalBus).Subscribe<RoomClearedSignal>(this.OnRoomCleared);
            ((ISignalBus)this.signalBus).Subscribe<DamagedSignal>(this.OnPlayerDamaged);
            ((ISignalBus)this.signalBus).Subscribe<CombatImpactSignal>(this.OnCombatImpact);
            this.subscribedToRoomCleared = true;
        }

        private void UnsubscribeRoomCleared()
        {
            if (!this.subscribedToRoomCleared || this.signalBus == null)
            {
                return;
            }

            ((ISignalBus)this.signalBus).Unsubscribe<RoomClearedSignal>(this.OnRoomCleared);
            ((ISignalBus)this.signalBus).Unsubscribe<DamagedSignal>(this.OnPlayerDamaged);
            ((ISignalBus)this.signalBus).Unsubscribe<CombatImpactSignal>(this.OnCombatImpact);
            this.subscribedToRoomCleared = false;
        }

        private void OnPlayerDamaged(DamagedSignal signal)
        {
            if (!HordeBudgetPace.IsSampling || !this.IsPlayer(signal.Target))
            {
                return;
            }

            if (this.IsHoldBlocking())
            {
                HordeBudgetPace.NoteHoldBlock();
                return;
            }

            HordeBudgetPace.NoteUnmitigated();
        }

        private void OnCombatImpact(CombatImpactSignal signal)
        {
            if (signal.Kind != CombatImpactKind.TimedBlock || !this.IsPlayer(signal.Target))
            {
                return;
            }

            HordeBudgetPace.NoteTimedBlock();
        }

        private bool IsPlayer(IHasHealth target)
        {
            if (target == null || this.playerRoot == null)
            {
                return false;
            }

            var owners = this.playerRoot.GetComponentsInChildren<IHasHealth>(true);
            for (var i = 0; i < owners.Length; i++)
            {
                if (ReferenceEquals(owners[i], target))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsHoldBlocking()
        {
            if (this.playerRoot == null)
            {
                return false;
            }

            var block = this.playerRoot.GetComponent<BlockModule>()
                ?? this.playerRoot.GetComponentInChildren<BlockModule>(true);
            return block != null && block.IsBlocking;
        }

        private void TrySubscribeRunEnded()
        {
            if (this.subscribedToRunEnded)
            {
                return;
            }

            this.resolveDependencies();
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
    }
}
