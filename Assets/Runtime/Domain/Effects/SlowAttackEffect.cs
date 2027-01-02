namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Holds the authored slow on a Chilled Condition. Attack tempo reads the live
    /// Condition and this entry; the Effect itself writes no mark.
    /// </summary>
    public sealed class SlowAttackEffect : Effect
    {
        public SlowAttackEffect(EffectContext context)
            : base(context)
        {
        }

        protected override void InvokeEffect()
        {
        }
    }
}
