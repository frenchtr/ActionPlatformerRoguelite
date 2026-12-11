using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public sealed class AddTapDamageFractionEffect : Effect
    {
        private readonly float amount;

        public AddTapDamageFractionEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            EffectStatResolver.Resolve<IBowScalars>(this.Situation.Subject)?.AddTapDamageFraction(this.amount);
        }
    }
}
