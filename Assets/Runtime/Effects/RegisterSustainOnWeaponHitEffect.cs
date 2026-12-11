using TravisRFrench.ActionPlatformerRoguelite.Runtime.Sustain;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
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
            var relay = EffectStatResolver.Resolve<ISustainOnWeaponHitRelay>(this.Situation.Subject);
            relay?.Add(this.healthAmount, this.manaAmount);
        }
    }
}