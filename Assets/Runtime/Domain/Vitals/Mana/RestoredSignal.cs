namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana
{
    public class RestoredSignal
    {
        public IManaRestoreSource Source { get; init; }
        public IHasMana Target { get; init; }
        public float Amount { get; init; }
    }
}
