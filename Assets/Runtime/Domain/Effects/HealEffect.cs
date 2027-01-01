using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class HealEffect : Effect
    {
        private readonly float amount;

        public HealEffect(EffectPayload payload, float amount)
            : base(payload)
        {
            this.amount = amount;
        }

        public HealEffect(EffectSituation situation, float amount)
            : base(situation)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            if (this.amount == 0f)
            {
                return;
            }

            var health = this.Host.Health;
            health?.Heal(this.SourceObject as IHealingSource, this.amount);
        }
    }
}
