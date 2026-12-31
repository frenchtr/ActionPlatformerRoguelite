namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana
{
    public readonly struct SpentSignal
    {
        public IManaSpendSource Source { get; init; }
        public IHasMana Target { get; init; }
        public float Amount { get; init; }
    }
}
