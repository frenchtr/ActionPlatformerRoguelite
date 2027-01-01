using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.VitalRegen;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddHealthRegenEffect : Effect
    {
        private readonly float amount;

        public AddHealthRegenEffect(EffectPayload payload, float amount)
            : base(payload)
        {
            this.amount = amount;
        }

        public AddHealthRegenEffect(EffectSituation situation, float amount)
            : base(situation)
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