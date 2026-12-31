using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.VitalRegen;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddHealthRegenEffect : Effect
    {
        private readonly float amount;

        public AddHealthRegenEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var regen = EffectStatResolver.Resolve<IVitalRegen>(this.Situation.Subject);
            regen?.AddHealthRegen(this.amount);
        }
    }
}