using System;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.CombatImpact;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using ExperienceModel = TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana;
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
        private int advanceDepth;
        private bool subscribedToRunEnded;
        private bool subscribedToRoomCleared;
        private RoomPacingSettings pacingSettings = RoomPacingSettings.Default;
        private readonly RunPacingSession pacing = new RunPacingSession(RoomPacingSettings.Default);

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

        /// <summary>
        /// Endless health factor times the player-level surplus. Depth stays on the room stamp.
        /// A missing player level contributes 1, so it never softens the spawn.
        /// </summary>
        public float CurrentEnemyHealthMultiplier =>
            this.EnemyStatMultiplier(this.chainGenerator.Recipe != null
                ? this.chainGenerator.Recipe.EnemyStatScalePerRoom
                : 0.04f) * this.CurrentLevelSurplusMultiplier();

        /// <summary>
        /// Endless damage factor times the same surplus. Damage still grows slower than health
        /// across endless rooms.
        /// </summary>
        public float CurrentEnemyDamageMultiplier =>
            this.EnemyStatMultiplier(this.chainGenerator.Recipe != null
                ? this.chainGenerator.Recipe.EnemyDamageScalePerRoom
                : 0.015f) * this.CurrentLevelSurplusMultiplier();

        public int CurrentChainIndex => this.navigator.CurrentChainIndex;

        public ModuleStreamer Streamer => this.window.Streamer;

        public EncounterChainNavigator Navigator => this.navigator;

        public EncounterChainDefinition EncounterChainDefinition => this.window.EncounterChainDefinition;

        public RunRoomSequenceRecipe RoomSequenceRecipe => this.chainGenerator.Recipe;

        public EncounterWindowCoordinator Window => this.window;

        public bool ThreatAllowed => this.pacing.ThreatAllowed;

        public RoomPacingSettings PacingSettings
        {
            get => this.pacingSettings;
            set
            {
                this.pacingSettings = value.ResolveUnset();
                this.pacing.Settings = this.pacingSettings;
                if (this.chainGenerator.Director is RoomPacingWeightDirector director)
                {
                    director.Settings = this.pacingSettings;
                }

                this.PublishPacing();
            }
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
                this.pacing.Reset();
                this.PublishPacing();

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
            this.pacing.Reset();
            this.PublishPacing();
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
            this.pacing.Reset();
            this.PublishPacing();
            if (this.chainGenerator.Director == null)
            {
                this.chainGenerator.Director = new RoomPacingWeightDirector(this.pacingSettings);
            }
            else if (this.chainGenerator.Director is RoomPacingWeightDirector pacingDirector)
            {
                pacingDirector.Settings = this.pacingSettings;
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
                this.pacing.Reset();
                this.PublishPacing();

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
            var advanceInProgress = this.advanceDepth > 0;
            // #region agent log
            try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"W1\",\"location\":\"RunController.AdvanceToIndexAsync:entry\",\"message\":\"advance request\",\"data\":{\"from\":" + this.navigator.CurrentChainIndex + ",\"to\":" + newIndex + ",\"runActive\":" + this.runActive.ToString().ToLower() + ",\"advanceInProgress\":" + advanceInProgress.ToString().ToLower() + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion
            if (advanceInProgress)
            {
                // #region agent log
                try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"W3\",\"location\":\"RunController.AdvanceToIndexAsync:reentrant\",\"message\":\"advance already in progress\",\"data\":{\"from\":" + this.navigator.CurrentChainIndex + ",\"to\":" + newIndex + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
                // #endregion
            }

            var epoch = this.window.StreamingEpoch;
            var tracker = this.runEndTracker != null ? this.runEndTracker.Tracker : null;
            var trackerHasEnded = tracker != null && tracker.HasEnded;
            var accepted = this.navigator.TryValidateAdvance(newIndex, this.runActive, trackerHasEnded);
            if (!accepted || !this.window.IsStreamingCurrent(epoch))
            {
                var chain = this.navigator.Chain;
                var indexInRange = chain != null
                    && newIndex > this.navigator.CurrentChainIndex
                    && newIndex < chain.Count;
                if (!accepted && !this.runActive && indexInRange)
                {
                    // #region agent log
                    try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"W4\",\"location\":\"RunController.AdvanceToIndexAsync:blocked\",\"message\":\"run inactive\",\"data\":{\"from\":" + this.navigator.CurrentChainIndex + ",\"to\":" + newIndex + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
                    // #endregion
                }

                return;
            }

            this.advanceDepth++;
            try
            {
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

                // #region agent log
                try { var _streamer = this.window.Streamer; System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"W1\",\"location\":\"RunController.AdvanceToIndexAsync:done\",\"message\":\"advanced\",\"data\":{\"newIndex\":" + newIndex + ",\"roomType\":\"" + this.navigator.Chain.GetRoomType(newIndex) + "\",\"wiredTarget\":" + this.navigator.WiredAdvanceTargetIndex + ",\"hasGate5\":" + (_streamer != null && _streamer.TryGet(5, out _)).ToString().ToLower() + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
                // #endregion

                Debug.Log(
                    $"[RunDriver] Advanced to chain index {newIndex} ({this.navigator.Chain.GetRoomType(newIndex)}).");
            }
            finally
            {
                this.advanceDepth--;
            }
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
            this.pacing.Reset();
            this.PublishPacing();
            this.runActive = false;
            // #region agent log
            try { System.IO.File.AppendAllText("/opt/cursor/logs/debug.log", "{\"hypothesisId\":\"W4\",\"location\":\"RunController.OnRunEnded\",\"message\":\"run ended\",\"data\":{\"outcome\":\"" + signal.Outcome + "\",\"currentIndex\":" + this.navigator.CurrentChainIndex + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n"); } catch { }
            // #endregion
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

            if (this.TryReadCurrentRoomType(out var clearedType))
            {
                this.pacing.NoteCleared(clearedType);
                this.PublishPacing();
            }

            if (!this.TryPlanRelief(out var chainIndex, out var roomType, out var sceneName))
            {
                return;
            }

            if (!this.TryCommitRetarget(chainIndex, roomType, sceneName))
            {
                return;
            }

            Debug.Log(
                $"[RunDriver] Room pacing retargeted chain index {chainIndex} to {roomType} ({sceneName}).");
            _ = this.window.ReplaceLoadedModuleAsync(chainIndex, sceneName);
            if (roomType == RoomType.Crossroads)
            {
                var portal = this.chainGenerator.Recipe.PortalGateSceneName;
                _ = this.window.ReplaceLoadedModuleAsync(
                    chainIndex + 1,
                    string.IsNullOrEmpty(portal) ? "PortalGate" : portal);
            }
        }

        private bool TryCommitRetarget(int chainIndex, RoomType roomType, string sceneName)
        {
            if (!this.window.CanReplaceModule(chainIndex))
            {
                return false;
            }

            var definition = this.window.EncounterChainDefinition;
            if (definition == null || !ReferenceEquals(definition, this.chainGenerator.RuntimeDefinition))
            {
                return false;
            }

            var gateIndex = chainIndex + 1;
            var portal = this.chainGenerator.Recipe != null
                ? this.chainGenerator.Recipe.PortalGateSceneName
                : null;
            if (string.IsNullOrEmpty(portal))
            {
                portal = "PortalGate";
            }

            var writesPortal = false;
            if (roomType == RoomType.Crossroads)
            {
                if (gateIndex >= definition.Count
                    || definition.GetEntry(gateIndex).RoomType != RoomType.Gate
                    || !this.window.CanReplaceModule(gateIndex))
                {
                    return false;
                }

                writesPortal = true;
            }

            var previous = definition.GetEntry(chainIndex);
            if (!definition.TrySetEntry(chainIndex, new EncounterChainEntry(sceneName, roomType)))
            {
                return false;
            }

            if (writesPortal && !definition.TrySetEntry(gateIndex, new EncounterChainEntry(portal, RoomType.Gate)))
            {
                definition.TrySetEntry(chainIndex, previous);
                return false;
            }

            return true;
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

            var portrait = this.pacing.ToPortrait(
                this.ReadHealthFraction(),
                this.ReadManaFraction(),
                this.ReadGold());
            return NextRoomReliefPlanner.TryPlanFromChain(
                chain,
                this.navigator.CurrentChainIndex,
                portrait,
                this.pacingSettings,
                this.chainGenerator.Recipe,
                this.chainGenerator.RunSeed,
                out chainIndex,
                out roomType,
                out sceneName);
        }

        private void OnRoomEntered(RoomEnteredSignal signal)
        {
            if (!this.runActive || signal.Room == null)
            {
                return;
            }

            this.pacing.NoteEntered(signal.Room.RoomType);
            this.PublishPacing();
        }

        private bool TryReadCurrentRoomType(out RoomType type)
        {
            var chain = this.navigator.Chain;
            var index = this.navigator.CurrentChainIndex;
            if (chain == null || index < 0 || index >= chain.Count)
            {
                type = default;
                return false;
            }

            type = chain.GetRoomType(index);
            return true;
        }

        private void PublishPacing()
        {
            var portrait = this.pacing.ToPortrait(
                this.ReadHealthFraction(),
                this.ReadManaFraction(),
                this.ReadGold());
            RunPacingDebug.Publish(portrait, this.pacingSettings);
            this.chainGenerator.RunState = portrait;
        }

        public void TickPacing(float deltaTime, in PacingObservation observation)
        {
            if (!this.runActive)
            {
                return;
            }

            this.pacing.Tick(deltaTime, observation, this.ReadHealthFraction());
            this.PublishPacing();
        }

        private float EnemyStatMultiplier(float scalePerRoom)
        {
            var rooms = EncounterProgress.CountEncounterRoomsReached(
                this.navigator.Chain,
                this.navigator.CurrentChainIndex);
            return EncounterStatScale.ForSpawn(this.EndlessActive, rooms, scalePerRoom);
        }

        private float CurrentLevelSurplusMultiplier()
        {
            var recipe = this.chainGenerator.Recipe;
            var xpPerRoom = recipe != null
                ? recipe.XpPerCombatRoom
                : PlayerLevelEnemyScale.DefaultXpPerCombatRoom;
            var scalePerLevel = recipe != null
                ? recipe.ScalePerSurplusLevel
                : PlayerLevelEnemyScale.DefaultScalePerSurplusLevel;
            var combatBefore = EncounterProgress.CountCombatRoomsBefore(
                this.navigator.Chain,
                this.navigator.CurrentChainIndex);
            return this.LevelSurplusMultiplier(combatBefore, xpPerRoom, scalePerLevel);
        }

        private float ReadHealthFraction()
        {
            return this.TryReadHealthFraction(out var fraction) ? fraction : 1f;
        }

        private float ReadManaFraction()
        {
            if (this.playerRoot == null)
            {
                return 1f;
            }

            var hasMana = this.playerRoot.GetComponent<IHasMana>()
                ?? this.playerRoot.GetComponentInChildren<IHasMana>(true);
            var mana = hasMana?.Mana;
            if (mana?.Maximum == null || mana.Maximum.Value <= 0f)
            {
                return 1f;
            }

            return RoomOfferUtility.ResolveVitalFraction(present: true, mana.GetPercentage());
        }

        private int ReadGold()
        {
            if (this.playerRoot == null)
            {
                return 0;
            }

            var wallet = this.playerRoot.GetComponent<GoldWalletBehaviour>()
                ?? this.playerRoot.GetComponentInChildren<GoldWalletBehaviour>(true);
            return wallet != null ? wallet.Balance : 0;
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

        private float LevelSurplusMultiplier(
            int combatRoomsBefore,
            float xpPerCombatRoom,
            float scalePerSurplusLevel)
        {
            if (!this.TryReadPlayerLevel(out var level, out var baseRequired))
            {
                return 1f;
            }

            return PlayerLevelEnemyScale.ForSpawn(
                level,
                combatRoomsBefore,
                xpPerCombatRoom,
                baseRequired,
                scalePerSurplusLevel);
        }

        private bool TryReadPlayerLevel(out int level, out float baseRequired)
        {
            level = 1;
            baseRequired = PlayerLevelEnemyScale.DefaultBaseRequired;
            if (this.playerRoot == null)
            {
                return false;
            }

            var hasExperience = this.playerRoot.GetComponent<IHasExperience>()
                ?? this.playerRoot.GetComponentInChildren<IHasExperience>(true);
            var experience = hasExperience?.Experience;
            if (experience == null)
            {
                return false;
            }

            level = experience.Level;
            if (experience is ExperienceModel concrete)
            {
                baseRequired = concrete.BaseRequired;
            }

            return true;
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
            ((ISignalBus)this.signalBus).Subscribe<RoomEnteredSignal>(this.OnRoomEntered);
            ((ISignalBus)this.signalBus).Subscribe<DamagedSignal>(this.OnPlayerDamaged);
            ((ISignalBus)this.signalBus).Subscribe<DamageAvoidedSignal>(this.OnDamageAvoided);
            ((ISignalBus)this.signalBus).Subscribe<CombatImpactSignal>(this.OnCombatImpact);
            ((ISignalBus)this.signalBus).Subscribe<EnemyAttackPhaseSignal>(this.OnEnemyAttackPhase);
            ((ISignalBus)this.signalBus).Subscribe<AttackDeflectedSignal>(this.OnAttackDeflected);
            this.subscribedToRoomCleared = true;
        }

        private void UnsubscribeRoomCleared()
        {
            if (!this.subscribedToRoomCleared || this.signalBus == null)
            {
                return;
            }

            ((ISignalBus)this.signalBus).Unsubscribe<RoomClearedSignal>(this.OnRoomCleared);
            ((ISignalBus)this.signalBus).Unsubscribe<RoomEnteredSignal>(this.OnRoomEntered);
            ((ISignalBus)this.signalBus).Unsubscribe<DamagedSignal>(this.OnPlayerDamaged);
            ((ISignalBus)this.signalBus).Unsubscribe<DamageAvoidedSignal>(this.OnDamageAvoided);
            ((ISignalBus)this.signalBus).Unsubscribe<CombatImpactSignal>(this.OnCombatImpact);
            ((ISignalBus)this.signalBus).Unsubscribe<EnemyAttackPhaseSignal>(this.OnEnemyAttackPhase);
            ((ISignalBus)this.signalBus).Unsubscribe<AttackDeflectedSignal>(this.OnAttackDeflected);
            this.subscribedToRoomCleared = false;
        }

        private void OnPlayerDamaged(DamagedSignal signal)
        {
            if (!this.IsPlayer(signal.Target))
            {
                return;
            }

            if (this.IsHoldBlocking())
            {
                this.pacing.NoteDefense();
                if (HordeBudgetPace.IsSampling)
                {
                    HordeBudgetPace.NoteHoldBlock();
                }

                return;
            }

            if (HordeBudgetPace.IsSampling)
            {
                HordeBudgetPace.NoteUnmitigated();
            }
        }

        private void OnDamageAvoided(DamageAvoidedSignal signal)
        {
            if (!this.IsPlayer(signal.Target))
            {
                return;
            }

            this.pacing.NoteDefense();
        }

        private void OnEnemyAttackPhase(EnemyAttackPhaseSignal signal)
        {
            if (signal.Phase == AttackExecutionPhase.Telegraph)
            {
                this.pacing.NoteTelegraph();
                return;
            }

            if (signal.Phase == AttackExecutionPhase.Active)
            {
                this.pacing.NoteAttack(PotentialDamageOf(signal.Source));
            }
        }

        private static float PotentialDamageOf(Component source)
        {
            return source is AICombatBehaviourBase verb ? Mathf.Max(0f, verb.PotentialDamage) : 0f;
        }

        private void OnAttackDeflected(AttackDeflectedSignal signal)
        {
            if (!this.IsPlayerComponent(signal.Parrier))
            {
                return;
            }

            this.pacing.NoteDefense();
        }

        private void OnCombatImpact(CombatImpactSignal signal)
        {
            if (!this.IsPlayer(signal.Target))
            {
                return;
            }

            if (signal.Kind == CombatImpactKind.TimedBlock)
            {
                HordeBudgetPace.NoteTimedBlock();
                this.pacing.NoteDefense();
                return;
            }

            if (signal.Kind == CombatImpactKind.ParryDeflect)
            {
                this.pacing.NoteDefense();
            }
        }

        private bool IsPlayerComponent(Component component)
        {
            if (component == null || this.playerRoot == null)
            {
                return false;
            }

            var transform = component.transform;
            return transform == this.playerRoot || transform.IsChildOf(this.playerRoot);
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
