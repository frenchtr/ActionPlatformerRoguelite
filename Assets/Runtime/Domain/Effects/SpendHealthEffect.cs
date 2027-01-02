using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Direct Health loss. Bypasses hit rules, mitigation, and damage type modifiers.
    /// </summary>
    public sealed class SpendHealthEffect : Effect
    {
        private readonly float amount;

        public SpendHealthEffect(EffectContext context, float amount)
            : base(context)
        {
            this.amount = amount;
        }

        protected override void InvokeEffect()
        {
            if (this.amount <= 0f)
            {
                return;
            }

            var health = this.Host.Health;
            health?.Spend(this.Source as IHealthSpendSource, this.amount);
        }
    }
}
