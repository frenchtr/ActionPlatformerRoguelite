using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class AddArrowLifetimeEffect : Effect
    {
        private readonly float amount;

        public AddArrowLifetimeEffect(EffectPayload payload, float amount)
            : base(payload)
        {
            this.amount = amount;
        }

        public AddArrowLifetimeEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            this.Host.BowScalars?.AddArrowLifetime(this.amount);
        }
    }
}
