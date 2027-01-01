using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Sustain;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class RegisterSustainOnKillEffect : Effect
    {
        private readonly float healthAmount;
        private readonly float manaAmount;

        public RegisterSustainOnKillEffect(EffectPayload payload, float healthAmount, float manaAmount)
            : base(payload)
        {
            this.healthAmount = healthAmount;
            this.manaAmount = manaAmount;
        }

        public RegisterSustainOnKillEffect(EffectSituation situation, float healthAmount, float manaAmount)
            : base(situation)
        {
            this.healthAmount = healthAmount;
            this.manaAmount = manaAmount;
        }

        protected override void InvokeEffect()
        {
            var relay = this.Host.SustainOnKillRelay;
            relay?.Add(this.healthAmount, this.manaAmount);
        }
    }
}