using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddTapDamageFractionEffect : Effect
    {
        private readonly float amount;

        public AddTapDamageFractionEffect(EffectContext context, float amount)
            : base(context)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            this.Host.BowScalars?.AddTapDamageFraction(this.amount);
        }
    }
}
