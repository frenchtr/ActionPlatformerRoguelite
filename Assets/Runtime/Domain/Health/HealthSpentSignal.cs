namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Health
{
    public readonly struct HealthSpentSignal
    {
        public IHealthSpendSource Source { get; init; }
        public IHasHealth Target { get; init; }
        public float Amount { get; init; }
    }
}
