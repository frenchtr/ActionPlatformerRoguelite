using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.IncomingDamageReduction;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddIncomingDamageReductionEffect : Effect
    {
        private readonly float amount;

        public AddIncomingDamageReductionEffect(EffectPayload payload, float amount)
            : base(payload)
        {
            this.amount = amount;
        }

        public AddIncomingDamageReductionEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var reduction = this.Host.IncomingDamageReduction;
            reduction?.AddReduction(this.amount);
        }
    }
}