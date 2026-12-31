namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Health
{
    public readonly struct HealthDeniedSignal
    {
        public IHealthSpendSource Source { get; init; }
        public IHasHealth Target { get; init; }
    }
}
