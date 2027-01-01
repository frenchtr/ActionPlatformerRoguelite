using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Creates a <see cref="DamageMitigator"/> and registers it on Health while the Condition lives.
    /// A later invoke refreshes the same mitigator from the new Magnitude.
    /// </summary>
    public sealed class DamageMitigatorEffect : Effect
    {
        private readonly float mitigationPercentage;
        private readonly float mitigationAmount;

        public DamageMitigatorEffect(
            EffectPayload payload,
            float mitigationPercentage,
            float mitigationAmount)
            : base(payload)
        {
            this.mitigationPercentage = mitigationPercentage;
            this.mitigationAmount = mitigationAmount;
        }

        protected override void InvokeEffect()
        {
            var health = this.Host.Health as Health;
            if (health == null)
            {
                return;
            }

            var owner = this.Payload.HasMagnitude ? this.Payload.Magnitude : 0f;
            var percentage = ConditionFactor.Resolve(this.mitigationPercentage, owner, 1f);
            var existing = health.FindDamageMitigator<DamageMitigator>();
            if (existing != null)
            {
                existing.Set(percentage, this.mitigationAmount);
                return;
            }

            health.AddDamageMitigator(
                new DamageMitigator(this.Host.Mana, percentage, this.mitigationAmount));
        }
    }
}
