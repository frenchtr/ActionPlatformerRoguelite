using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddTapDamageFractionEffect : Effect
    {
        private readonly float amount;

        public AddTapDamageFractionEffect(EffectPayload payload, float amount)
            : base(payload)
        {
            this.amount = amount;
        }

        public AddTapDamageFractionEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            this.Host.BowScalars?.AddTapDamageFraction(this.amount);
        }
    }
}
