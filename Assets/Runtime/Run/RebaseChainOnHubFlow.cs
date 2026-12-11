using System;
using System.Threading.Tasks;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Trailing-hub enter, re-anchor, and recenter so the next Hub exit can begin another run.
    /// </summary>
    public sealed class RebaseChainOnHubFlow
    {
        private readonly EncounterChainNavigator navigator;
        private readonly EncounterWindowCoordinator window;
        private readonly ChainSeamCoordinator seam;
        private readonly Func<Transform> getPlayerRoot;
        private readonly Action<Transform> setPlayerRoot;
        private readonly Func<RunEndTrackerBehaviour> getRunEndTracker;
        private readonly Func<RunHubChromePublisher> ensureHubChrome;
        private readonly Action<bool> setRunActive;
        private readonly Func<bool> getReanchorInProgress;
        private readonly Action<bool> setReanchorInProgress;
        private readonly Action prepareNextRunChain;

        public RebaseChainOnHubFlow(
            EncounterChainNavigator navigator,
            EncounterWindowCoordinator window,
            ChainSeamCoordinator seam,
            Func<Transform> getPlayerRoot,
            Action<Transform> setPlayerRoot,
            Func<RunEndTrackerBehaviour> getRunEndTracker,
            Func<RunHubChromePublisher> ensureHubChrome,
            Action<bool> setRunActive,
            Func<bool> getReanchorInProgress,
            Action<bool> setReanchorInProgress,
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
            this.setRunActive = setRunActive ?? throw new ArgumentNullException(nameof(setRunActive));
            this.getReanchorInProgress = getReanchorInProgress
                ?? throw new ArgumentNullException(nameof(getReanchorInProgress));
            this.setReanchorInProgress = setReanchorInProgress
                ?? throw new ArgumentNullException(nameof(setReanchorInProgress));
            this.prepareNextRunChain = prepareNextRunChain;
        }

        /// <summary>
        /// After victory finalizes, resume re-anchor when the player is already in the trailing Hub —
        /// including the early-enter case where the seam was unwired while waiting for <c>HasEnded</c>.
        /// </summary>
        public static bool ShouldResumeAfterVictory(
            EncounterChainNavigator navigator,
            bool playerInTrailingHub)
        {
            if (!playerInTrailingHub || navigator == null)
            {
                return false;
            }

            return navigator.IsTrailingHubCatchUpEligible()
                   || navigator.IsTrailingHubWireTarget();
        }

        public async Task OnTrailingHubEnteredAsync()
        {
            if (this.getReanchorInProgress())
            {
                return;
            }

            var chain = this.navigator.Chain;
            var streamer = this.window.Streamer;
            if (chain == null || streamer == null)
            {
                return;
            }

            // Never park the chain index on the trailing Hub unless that module is loaded.
            // Doing so clears the advance wire and the player runs out of rooms.
            var hubLoaded = streamer.TryGet(chain.TrailingHubIndex, out _);
            if (!ChainProgressionRules.CanCommitTrailingHubIndex(hubLoaded))
            {
                Debug.LogError(
                    "[RebaseChainOnHubFlow] Trailing Hub not loaded — deferring enter/re-anchor.");
                return;
            }

            this.seam.UnwireAdvanceListener();
            this.navigator.CommitAdvance(chain.TrailingHubIndex);
            this.setRunActive(false);

            var tracker = this.getRunEndTracker()?.Tracker;
            if (tracker != null && !tracker.HasEnded)
            {
                Debug.Log("[RebaseChainOnHubFlow] Entered trailing Hub before run end — waiting to re-anchor.");
                return;
            }

            Debug.Log("[RebaseChainOnHubFlow] Entered trailing Hub — re-anchoring chain for next run.");
            await this.ReanchorChainOnCurrentHubAsync();
        }

        public async Task ReanchorChainOnCurrentHubAsync()
        {
            if (this.getReanchorInProgress())
            {
                return;
            }

            var definition = this.window.EncounterChainDefinition;
            var streamer = this.window.Streamer;
            var chain = this.navigator.Chain;
            if (definition == null || streamer == null || chain == null)
            {
                return;
            }

            if (!streamer.TryGet(this.navigator.CurrentChainIndex, out var hub) || hub == null)
            {
                Debug.LogError("[RebaseChainOnHubFlow] Cannot re-anchor — current Hub module missing.");
                return;
            }

            var epoch = this.window.StreamingEpoch;
            this.setReanchorInProgress(true);
            try
            {
                if (!this.window.IsStreamingCurrent(epoch))
                {
                    return;
                }

                this.seam.UnwireAdvanceListener();
                await streamer.ReanchorKeepingModuleAsStartAsync(hub);
                if (!this.window.IsStreamingCurrent(epoch))
                {
                    return;
                }

                var playerRoot = this.getPlayerRoot();
                if (playerRoot == null)
                {
                    playerRoot = FindPlayerRoot();
                    this.setPlayerRoot(playerRoot);
                }

                streamer.RecenterHubToOrigin(hub, playerRoot);

                // Build the next run's order before rebinding so Hub exit already points at it.
                this.prepareNextRunChain?.Invoke();
                definition = this.window.EncounterChainDefinition;
                if (definition == null)
                {
                    Debug.LogError("[RebaseChainOnHubFlow] Cannot re-anchor — encounter chain missing after regenerate.");
                    return;
                }

                this.navigator.Reanchor(definition);
                this.setRunActive(false);
                this.window.MarkPrepared();

                await this.window.EnsureWestCapAsync();
                if (!this.window.IsStreamingCurrent(epoch))
                {
                    return;
                }

                await this.window.EnsurePreloadWindowAsync();
                if (!this.window.IsStreamingCurrent(epoch))
                {
                    return;
                }

                await this.seam.WireAdvanceListenerAsync(epoch);

                Debug.Log(
                    $"[RebaseChainOnHubFlow] Re-anchored encounter chain on Hub as index 0 " +
                    $"(ahead={this.window.PreloadAhead}, westCap={streamer.HasWestCap}, loaded={streamer.LoadedCount}).");

                this.ensureHubChrome().Publish(isAvailable: true);
            }
            finally
            {
                this.setReanchorInProgress(false);
            }
        }

        private static Transform FindPlayerRoot()
        {
            var tagged = GameObject.FindGameObjectWithTag("Player");
            return tagged != null ? tagged.transform : null;
        }
    }
}
