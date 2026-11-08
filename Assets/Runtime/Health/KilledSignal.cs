namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Health
{
    public readonly struct KilledSignal
    {
        public IHasHealth Target { get; init; }
        public IDamageSource Killer { get; init; }
    }
}
