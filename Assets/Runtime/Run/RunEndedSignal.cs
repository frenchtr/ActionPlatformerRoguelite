namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    public readonly struct RunEndedSignal
    {
        public RunOutcome Outcome { get; init; }
        public RunSummaryData Summary { get; init; }
    }
}
