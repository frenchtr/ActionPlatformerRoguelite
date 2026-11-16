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
    }
}
