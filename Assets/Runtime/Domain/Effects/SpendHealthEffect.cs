using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Direct Health loss. Bypasses hit rules, mitigation, and damage type modifiers.
    /// </summary>
    public sealed class SpendHealthEffect : Effect
    {
        private readonly float amount;

        public SpendHealthEffect(EffectPayload payload, float amount)
            : base(payload)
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
            health?.Spend(this.SourceObject as IHealthSpendSource, this.amount);
        }
    }
}
