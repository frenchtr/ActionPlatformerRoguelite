namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Ability
{
    public readonly struct AbilityCastSignal
    {
        public IHasAbilityCooldown Target { get; init; }
    }
}
