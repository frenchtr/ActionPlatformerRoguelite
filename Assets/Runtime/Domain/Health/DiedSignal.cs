namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Health
{
    public readonly struct DiedSignal
    {
        public IDamageSource Source { get; init; }
        public IHasHealth Target { get; init; }
        public IDamageType Type { get; init; }
    }
}
