namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Holds the authored slow on a Chilled Condition. Attack tempo reads the live
    /// Condition and this entry; the Effect itself writes no mark.
    /// </summary>
    public sealed class SlowAttackEffect : Effect
    {
        public SlowAttackEffect(EffectPayload payload)
            : base(payload)
        {
        }

        protected override void InvokeEffect()
        {
        }
    }
}
