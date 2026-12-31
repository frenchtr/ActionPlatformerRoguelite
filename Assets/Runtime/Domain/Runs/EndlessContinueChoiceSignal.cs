namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs
{
    /// <summary>
    /// Player choice from the post-boss endless prompt.
    /// </summary>
    public readonly struct EndlessContinueChoiceSignal
    {
        public EndlessContinueChoiceSignal(bool continueRun)
        {
            this.ContinueRun = continueRun;
        }

        public bool ContinueRun { get; }
    }

    /// <summary>
    /// A new run is starting, or the previous one was abandoned. Endless state must drop.
    /// </summary>
    public readonly struct RunCycleResetSignal
    {
    }
}
