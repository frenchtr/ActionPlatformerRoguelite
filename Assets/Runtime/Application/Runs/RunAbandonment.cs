namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Drops an in-progress run without the death or victory summary and without a meta payout.
    /// Hub placement and generated-room teardown stay with <see cref="RestoreHubOnDeathFlow"/>.
    /// </summary>
    public static class RunAbandonment
    {
        public static void ClearWithoutPayout(IRunSession session, RunEndTracker tracker)
        {
            session?.EndRun();
            tracker?.ClearExperienceForAbandon();
        }
    }
}
