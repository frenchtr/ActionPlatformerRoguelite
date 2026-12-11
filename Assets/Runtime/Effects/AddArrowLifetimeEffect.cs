using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public sealed class AddArrowLifetimeEffect : Effect
    {
        private readonly float amount;

        public AddArrowLifetimeEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            EffectStatResolver.Resolve<IBowScalars>(this.Situation.Subject)?.AddArrowLifetime(this.amount);
        }
    }
}
