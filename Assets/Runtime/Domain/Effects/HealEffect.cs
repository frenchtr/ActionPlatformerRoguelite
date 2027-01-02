using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    public sealed class HealEffect : Effect
    {
        private readonly float amount;

        public HealEffect(EffectContext context, float amount)
            : base(context)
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
            health?.Heal(this.Source as IHealingSource, this.amount);
        }
    }
}
