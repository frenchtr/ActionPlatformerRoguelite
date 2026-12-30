namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Health
{
    public readonly struct KilledSignal
    {
        public IHasHealth Target { get; init; }
        public IDamageSource Killer { get; init; }
    }
}
