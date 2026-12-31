using System;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Drops the in-flight chain, unloads generated rooms, reloads Hub, and places + revives the player.
    /// </summary>
    public sealed class RestoreHubOnDeathFlow
    {
        private readonly EncounterChainNavigator navigator;
        private readonly EncounterWindowCoordinator window;
        private readonly ChainSeamCoordinator seam;
        private readonly Func<Transform> getPlayerRoot;
        private readonly Action<Transform> setPlayerRoot;
        private readonly Func<RunEndTrackerBehaviour> getRunEndTracker;
        private readonly Func<RunHubChromePublisher> ensureHubChrome;
        private readonly Action resolveDependencies;
        private readonly Func<Task> ensureChainPreparedAndWiredAsync;
        private readonly Action<bool> setRunActive;
        private readonly Action prepareNextRunChain;

        public RestoreHubOnDeathFlow(
            EncounterChainNavigator navigator,
            EncounterWindowCoordinator window,
            ChainSeamCoordinator seam,
            Func<Transform> getPlayerRoot,
            Action<Transform> setPlayerRoot,
            Func<RunEndTrackerBehaviour> getRunEndTracker,
            Func<RunHubChromePublisher> ensureHubChrome,
            Action resolveDependencies,
            Func<Task> ensureChainPreparedAndWiredAsync,
            Action<bool> setRunActive,
            Action prepareNextRunChain = null)
        {
            this.navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
            this.window = window ?? throw new ArgumentNullException(nameof(window));
            this.seam = seam ?? throw new ArgumentNullException(nameof(seam));
            this.getPlayerRoot = getPlayerRoot ?? throw new ArgumentNullException(nameof(getPlayerRoot));
            this.setPlayerRoot = setPlayerRoot ?? throw new ArgumentNullException(nameof(setPlayerRoot));
            this.getRunEndTracker = getRunEndTracker
                ?? throw new ArgumentNullException(nameof(getRunEndTracker));
            this.ensureHubChrome = ensureHubChrome
                ?? throw new ArgumentNullException(nameof(ensureHubChrome));
            this.resolveDependencies = resolveDependencies
                ?? throw new ArgumentNullException(nameof(resolveDependencies));
            this.ensureChainPreparedAndWiredAsync = ensureChainPreparedAndWiredAsync
                ?? throw new ArgumentNullException(nameof(ensureChainPreparedAndWiredAsync));
            this.setRunActive = setRunActive ?? throw new ArgumentNullException(nameof(setRunActive));
            this.prepareNextRunChain = prepareNextRunChain;
        }

        public async Task ExecuteAsync()
        {
            // Bump first so a combat-room advance still loading the next modules cannot
            // unwire or unload the chain this reset is about to build.
            this.window.InvalidateStreaming();
            this.seam.UnwireAdvanceListener();
            if (this.window.Streamer != null)
            {
                // Those loads have to finish discarding before the sweep. Otherwise the
                // next Gate / TeachingHorde appears after the new chain is armed, with
                // the previous airlock still shut.
                await this.window.Streamer.WaitForLoadsIdleAsync();
                await this.window.Streamer.UnloadAllAsync();
            }

            await RunSceneLoader.UnloadGeneratedRunScenesAsync();

            this.setRunActive(false);
            this.navigator.ResetForDeathRecovery();
            this.window.ClearStreamer();

            // Keep Gameplay alive; reload Hub additively under it.
            await RunSceneLoader.LoadHubAsync();

            // Stand on Hub spawn before the next rooms snap in. Reloading TeachingHorde
            // on top of the combat pose seals that entrance and can pass the Hub exit throat.
            this.PlacePlayerInHubAndRevive();

            this.prepareNextRunChain?.Invoke();
            await this.ensureChainPreparedAndWiredAsync();
            this.ensureHubChrome().Publish(isAvailable: true);
        }

        public void PlacePlayerInHubAndRevive()
        {
            this.resolveDependencies();

            var playerRoot = this.getPlayerRoot();
            if (playerRoot == null)
            {
                playerRoot = FindPlayerRoot();
                this.setPlayerRoot(playerRoot);
            }

            var hub = this.ResolveHubModule();
            if (hub != null)
            {
                HubPlayerPlacement.TryPlacePlayerAtHub(hub, playerRoot);
            }
            else
            {
                Debug.LogError("[RestoreHubOnDeathFlow] Death recovery could not resolve Hub for player placement.");
            }

            var root = this.getPlayerRoot() ?? FindPlayerRoot();
            HealthBehaviour playerHealth = null;
            if (root != null)
            {
                playerHealth = root.GetComponent<HealthBehaviour>()
                    ?? root.GetComponentInChildren<HealthBehaviour>(true);
            }

            playerHealth?.Health?.Reset();
            this.getRunEndTracker()?.Tracker?.ResetForNewRun();
        }

        private LevelModule ResolveHubModule()
        {
            var streamer = this.window.Streamer;
            var chain = this.navigator.Chain;
            if (streamer != null
                && chain != null
                && streamer.TryGet(chain.StartHomeIndex, out var streamed)
                && streamed != null)
            {
                return streamed;
            }

            return EncounterWindowCoordinator.TryFindStartHubLevelModule(out var hub, out _)
                ? hub
                : null;
        }

        private static Transform FindPlayerRoot()
        {
            var tagged = GameObject.FindGameObjectWithTag("Player");
            return tagged != null ? tagged.transform : null;
        }
    }
}
