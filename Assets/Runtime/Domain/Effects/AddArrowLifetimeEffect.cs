using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddArrowLifetimeEffect : Effect
    {
        private readonly float amount;

        public AddArrowLifetimeEffect(EffectContext context, float amount)
            : base(context)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            this.Host.BowScalars?.AddArrowLifetime(this.amount);
        }
    }
}
