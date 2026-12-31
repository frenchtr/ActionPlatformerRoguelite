namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    public readonly struct AbilityChargesChangedSignal
    {
        public IHasAbilityCharges Target { get; init; }
        public int Charges { get; init; }
        public int MaxCharges { get; init; }
        public float RechargeRemaining { get; init; }
        public float RechargeDuration { get; init; }
    }
}
