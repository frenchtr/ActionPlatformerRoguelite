using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.IncomingDamageReduction;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddIncomingDamageReductionEffect : Effect
    {
        private readonly float amount;

        public AddIncomingDamageReductionEffect(EffectContext context, float amount)
            : base(context)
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