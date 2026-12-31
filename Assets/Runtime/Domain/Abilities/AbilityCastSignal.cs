namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    public readonly struct AbilityCastSignal
    {
        public IHasAbilityCooldown Target { get; init; }
    }
}
