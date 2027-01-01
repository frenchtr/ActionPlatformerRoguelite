using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Applies one-shot pulse damage to distinct health owners, skipping the caster.
    /// </summary>
    public static class SignatureAbilityPulse
    {
        public static int ApplyHits(
            IDamageSource source,
            IHasHealth self,
            IEnumerable<IHasHealth> targets,
            float damage,
            IDamageType type = null)
        {
            if (source == null || targets == null || damage <= 0f)
            {
                return 0;
            }

            var hitCount = 0;
            var hitThisPulse = new HashSet<IHasHealth>();

            foreach (var target in targets)
            {
                if (target == null
                    || ReferenceEquals(target, self)
                    || !hitThisPulse.Add(target))
                {
                    continue;
                }

                var amount = BackstabDamage.Resolve(source, target, damage);
                target.Health.TakeDamage(source, amount, DamageTypes.Resolve(type));
                hitCount++;
            }

            return hitCount;
        }
    }
}
