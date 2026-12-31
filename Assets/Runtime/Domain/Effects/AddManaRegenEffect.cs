using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.VitalRegen;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddManaRegenEffect : Effect
    {
        private readonly float amount;

        public AddManaRegenEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            var regen = EffectStatResolver.Resolve<IVitalRegen>(this.Situation.Subject);
            regen?.AddManaRegen(this.amount);
        }
    }
}