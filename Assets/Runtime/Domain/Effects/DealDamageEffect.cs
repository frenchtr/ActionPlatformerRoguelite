using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Deals typed damage. Authored amount is the effect Magnitude; a supplied
    /// payload Magnitude is the owner contribution from the condition factor.
    /// A keyword, when present, scales that live value from the originator's layer.
    /// </summary>
    public sealed class DealDamageEffect : Effect
    {
        private readonly float amount;
        private readonly IDamageType damageType;
        private readonly IKeyword keyword;

        public DealDamageEffect(
            EffectPayload payload,
            float amount,
            IDamageType damageType,
            IKeyword keyword = null)
            : base(payload)
        {
            this.amount = amount;
            this.damageType = damageType;
            this.keyword = keyword;
        }

        public IKeyword Keyword => this.keyword;

        protected override void InvokeEffect()
        {
            var owner = this.Payload.HasMagnitude ? this.Payload.Magnitude : 0f;
            var damage = ConditionFactor.Resolve(this.amount, owner, 1f);
            damage = this.ScaleKeyword(damage);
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

        private float ScaleKeyword(float damage)
        {
            if (this.keyword == null)
            {
                return damage;
            }

            var stats = this.ResolveOriginatorStats();
            return stats != null ? stats.ScaleKeyword(this.keyword, damage) : damage;
        }

        private IPlayerStats ResolveOriginatorStats()
        {
            var originator = this.Payload.Originator;
            if (originator != null)
            {
                var stats = originator.GetComponent<IPlayerStats>()
                    ?? originator.GetComponentInParent<IPlayerStats>();
                if (stats != null)
                {
                    return stats;
                }
            }

            return this.Host?.PlayerStats;
        }
    }
}
