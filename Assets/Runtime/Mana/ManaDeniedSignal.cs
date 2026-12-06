namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana
{
    public readonly struct ManaDeniedSignal
    {
        public IManaSpendSource Source { get; init; }
        public IHasMana Target { get; init; }
    }
}
