using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Non-alloc box overlap damage utility with target deduplication and optional ally filtering.
    /// </summary>
    public static class HitboxUtility
    {
        private static readonly Collider[] HitBuffer = new Collider[16];

        public static int ApplyBoxDamage(
            IDamageSource source,
            Transform selfRoot,
            Vector3 worldCenter,
            Vector3 worldSize,
            float damage,
            LayerMask hitMask,
            ISet<int> hitTargetsThisSwing,
            bool ignoreAllies = true,
            IDamageType type = null)
        {
            if (damage <= 0f)
            {
                return 0;
            }

            var halfExtents = worldSize * 0.5f;
            var hitCount = Physics.OverlapBoxNonAlloc(
                worldCenter,
                halfExtents,
                HitBuffer,
                Quaternion.identity,
                hitMask,
                QueryTriggerInteraction.Ignore);

            var applied = 0;
            for (var i = 0; i < hitCount; i++)
            {
                var hit = HitBuffer[i];
                if (hit == null)
                {
                    continue;
                }

                if (selfRoot != null && hit.transform.root == selfRoot)
                {
                    continue;
                }

                if (ignoreAllies && hit.GetComponentInParent<EnemyDeath>() != null)
                {
                    continue;
                }

                var target = hit.GetComponentInParent<IHasHealth>();
                if (target?.Health == null || target.Health.Current.Value <= 0f)
                {
                    continue;
                }

                if (selfRoot != null && target is Component comp && comp.transform.root == selfRoot)
                {
                    continue;
                }

                var id = target.GetHashCode();
                if (hitTargetsThisSwing != null && !hitTargetsThisSwing.Add(id))
                {
                    continue;
                }

                var amount = BackstabDamage.Resolve(source, target, damage);
                target.Health.TakeDamage(source, amount, DamageTypes.Resolve(type));
                applied++;
            }

            return applied;
        }
    }
}
