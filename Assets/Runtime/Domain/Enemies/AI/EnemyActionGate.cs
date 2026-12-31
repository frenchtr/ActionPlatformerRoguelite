using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Tells enemy AI whether an Ability effect stops the enemy from acting. A Grapple pull
    /// suppresses the target until the arrival hit resolves; the arrival stun holds it longer.
    /// </summary>
    public static class EnemyActionGate
    {
        public static bool IsBlocked(GameObject enemy)
        {
            if (enemy == null)
            {
                return false;
            }

            var suppression = enemy.GetComponentInParent<TargetSuppression>();
            if (suppression != null && suppression.IsSuppressed)
            {
                return true;
            }

            var stun = enemy.GetComponentInParent<StunMark>();
            return stun != null && stun.IsStunned;
        }
    }
}
