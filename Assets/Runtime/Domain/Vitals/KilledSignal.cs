namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals
{
    public readonly struct KilledSignal
    {
        public IHasHealth Target { get; init; }
        public IDamageSource Killer { get; init; }
    }
}
