using TravisRFrench.ActionPlatformerRoguelite.Runtime.IncomingDamageReduction;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public sealed class AddIncomingDamageReductionEffect : Effect
    {
        private readonly float amount;

        public AddIncomingDamageReductionEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var reduction = EffectStatResolver.Resolve<IIncomingDamageReduction>(this.Situation.Subject);
            reduction?.AddReduction(this.amount);
        }
    }
}