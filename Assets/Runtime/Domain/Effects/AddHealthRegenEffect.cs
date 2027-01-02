using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.VitalRegen;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddHealthRegenEffect : Effect
    {
        private readonly float amount;

        public AddHealthRegenEffect(EffectContext context, float amount)
            : base(context)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var regen = this.Host.VitalRegen;
            regen?.AddHealthRegen(this.amount);
        }
    }
}