using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Sustain;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class RegisterSustainOnKillEffect : Effect
    {
        private readonly float healthAmount;
        private readonly float manaAmount;

        public RegisterSustainOnKillEffect(EffectSituation situation, float healthAmount, float manaAmount)
            : base(situation)
        {
            this.healthAmount = healthAmount;
            this.manaAmount = manaAmount;
        }

        protected override void InvokeEffect()
        {
            var relay = EffectStatResolver.Resolve<ISustainOnKillRelay>(this.Situation.Subject);
            relay?.Add(this.healthAmount, this.manaAmount);
        }
    }
}