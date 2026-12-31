namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana
{
    public readonly struct ManaDeniedSignal
    {
        public IManaSpendSource Source { get; init; }
        public IHasMana Target { get; init; }
    }
}
