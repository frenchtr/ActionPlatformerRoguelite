using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Sustain;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class RegisterSustainOnWeaponHitEffect : Effect
    {
        private readonly float healthAmount;
        private readonly float manaAmount;

        public RegisterSustainOnWeaponHitEffect(EffectSituation situation, float healthAmount, float manaAmount)
            : base(situation)
        {
            this.healthAmount = healthAmount;
            this.manaAmount = manaAmount;
        }

        protected override void InvokeEffect()
        {
            var relay = this.Situation.Host.SustainOnWeaponHitRelay;
            relay?.Add(this.healthAmount, this.manaAmount);
        }
    }
}