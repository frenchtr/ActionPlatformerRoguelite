using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.VitalRegen;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddManaRegenEffect : Effect
    {
        private readonly float amount;

        public AddManaRegenEffect(EffectContext context, float amount)
            : base(context)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var regen = this.Host.VitalRegen;
            regen?.AddManaRegen(this.amount);
        }
    }
}