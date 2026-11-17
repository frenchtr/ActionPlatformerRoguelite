namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Pure helpers for encounter-chain progression decisions (EditMode-testable).
    /// </summary>
    public static class ChainProgressionRules
    {
        /// <summary>
        /// True when a progression mutation (advance / begin / re-anchor) may start.
        /// </summary>
        public static bool CanStartProgression(
            bool advanceInProgress,
            bool beginInProgress,
            bool reanchorInProgress)
        {
            return !advanceInProgress && !beginInProgress && !reanchorInProgress;
        }

        /// <summary>
        /// After a chunk fails to load, stop extending the preload window so later
        /// indices are not snapped across a gap.
        /// </summary>
        public static bool ShouldAbortPreloadAfterFailedLoad(bool loadSucceeded)
        {
            return !loadSucceeded;
        }

        /// <summary>
        /// Trailing Hub arrived before victory — defer re-anchor and mark pending.
        /// </summary>
        public static bool ShouldDeferTrailingHubReanchor(bool runHasEnded)
        {
            return !runHasEnded;
        }

        /// <summary>
        /// After re-anchor, keep/reinstall an east seal when the real next Gate is missing.
        /// </summary>
        public static bool ShouldSealStartHubEast(bool nextGateLoaded)
        {
            return !nextGateLoaded;
        }

        /// <summary>
        /// Gate throat Entered is easy to miss; once the player is on/past the Gate module
        /// (west coupler crossed), progression should still advance.
        /// </summary>
        public static bool ShouldCatchUpGateByModulePosition(bool playerInThroat, bool playerOnOrPastModule)
        {
            return playerInThroat || playerOnOrPastModule;
        }

        /// <summary>
        /// Never park <c>currentChainIndex</c> on the trailing Hub unless that Hub module is
        /// loaded. Doing so clears the advance wire (<c>next &gt;= Count</c>) and reads as
        /// "ran out of rooms."
        /// </summary>
        public static bool CanCommitTrailingHubIndex(bool trailingHubLoaded)
        {
            return trailingHubLoaded;
        }

        /// <summary>
        /// When parked at the end of the finite chain with the Hub present, re-anchor once
        /// victory is final. Do not use mere <c>pendingPostVictoryReanchor</c> — that flag is
        /// also set when the player arrives before the run ends.
        /// </summary>
        public static bool ShouldRetryReanchorAtTrailingHub(
            bool atTrailingHubIndex,
            bool trailingHubLoaded,
            bool reanchorInProgress,
            bool runHasEnded)
        {
            return atTrailingHubIndex
                   && trailingHubLoaded
                   && !reanchorInProgress
                   && runHasEnded;
        }
    }
}
