using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.VitalRegen;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddManaRegenEffect : Effect
    {
        private readonly float amount;

        public AddManaRegenEffect(EffectPayload payload, float amount)
            : base(payload)
        {
            this.amount = amount;
        }

        public AddManaRegenEffect(EffectSituation situation, float amount)
            : base(situation)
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