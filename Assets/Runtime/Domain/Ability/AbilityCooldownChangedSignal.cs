namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Ability
{
    public readonly struct AbilityCooldownChangedSignal
    {
        public IHasAbilityCooldown Target { get; init; }
        public float Remaining { get; init; }
        public float Duration { get; init; }
        public bool IsReady { get; init; }
    }
}
