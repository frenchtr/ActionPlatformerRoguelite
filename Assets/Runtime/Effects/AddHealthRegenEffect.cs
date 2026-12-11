using TravisRFrench.ActionPlatformerRoguelite.Runtime.VitalRegen;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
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