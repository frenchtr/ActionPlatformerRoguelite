namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals
{
    public readonly struct HealthDeniedSignal
    {
        public IHealthSpendSource Source { get; init; }
        public IHasHealth Target { get; init; }
    }
}
