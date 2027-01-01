using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Deals typed damage. Authored amount is the effect Magnitude; a supplied
    /// payload Magnitude is the owner contribution from the condition factor.
    /// </summary>
    public sealed class DealDamageEffect : Effect
    {
        private readonly float amount;
        private readonly IDamageType damageType;

        public DealDamageEffect(EffectPayload payload, float amount, IDamageType damageType)
            : base(payload)
        {
            this.amount = amount;
            this.damageType = damageType;
        }

        protected override void InvokeEffect()
        {
            var owner = this.Payload.HasMagnitude ? this.Payload.Magnitude : 0f;
            var damage = ConditionFactor.Resolve(this.amount, owner, 1f);
            if (damage <= 0f)
            {
                return;
            }

            var health = this.Host.Health;
            health?.TakeDamage(
                this.SourceObject as IDamageSource,
                damage,
                DamageTypes.Resolve(this.damageType));
        }
    }
}
