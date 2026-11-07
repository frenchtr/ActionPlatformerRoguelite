namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Health
{
    public class HealedSignal
    {
        public IHealingSource Source { get; init; }
        public IHasHealth Target { get; init; }
        public float Amount { get; init; }
    }
}
