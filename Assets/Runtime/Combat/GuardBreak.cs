using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat
{
    /// <summary>
    /// Opens a guarding target when a heavy swing connects (APR-244 via APR-235 hold).
    /// Call before <see cref="IHealth.TakeDamage"/> so the breaking hit lands through the open guard.
    /// </summary>
    public static class GuardBreak
    {
        public const float OpenSeconds = 1.25f;

        public static bool Try(IDamageSource source, IHasHealth target)
        {
            if (source is not IGuardBreakSource breaker || !breaker.BreaksGuard)
            {
                return false;
            }

            var guard = Find(target);
            if (guard == null || !guard.IsGuarding)
            {
                return false;
            }

            guard.Break(OpenSeconds);
            return true;
        }

        private static IBreakableGuard Find(IHasHealth target)
        {
            if (target is IBreakableGuard self)
            {
                return self;
            }

            if (target is not Component component)
            {
                return null;
            }

            return component.GetComponent<IBreakableGuard>()
                ?? component.GetComponentInParent<IBreakableGuard>();
        }
    }
}
