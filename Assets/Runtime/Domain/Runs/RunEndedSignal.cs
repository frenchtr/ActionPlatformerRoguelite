namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs
{
    public readonly struct RunEndedSignal
    {
        public RunOutcome Outcome { get; init; }
        public RunSummaryData Summary { get; init; }
    }
}
