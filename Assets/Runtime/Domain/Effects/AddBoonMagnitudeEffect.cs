using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddBoonMagnitudeEffect : Effect
    {
        private readonly string key;
        private readonly float amount;

        public AddBoonMagnitudeEffect(EffectPayload payload, string key, float amount)
            : base(payload)
        {
            this.key = key;
            this.amount = amount;
        }

        public AddBoonMagnitudeEffect(EffectSituation situation, string key, float amount)
            : base(situation)
        {
            this.key = key;
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            this.Host.BoonRules?.AddMagnitude(this.key, this.amount);
        }
    }
}
