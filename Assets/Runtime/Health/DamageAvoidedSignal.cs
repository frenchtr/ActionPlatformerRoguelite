namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Health
{
    /// <summary>
    /// A hit that reached the body and was ignored because of temporary invulnerability
    /// (dash or backstep i-frames). The sticky god-mode latch does not publish this.
    /// </summary>
    public readonly struct DamageAvoidedSignal
    {
        public IDamageSource Source { get; init; }

        public IHasHealth Target { get; init; }

        public float Amount { get; init; }
    }
}
