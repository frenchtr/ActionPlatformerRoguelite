using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Picks the nearest living on-screen enemy in facing for Shadowstep Stage 2.
    /// A small viewport-edge margin keeps a foe just leaving the frame markable.
    /// </summary>
    public static class ShadowstepTargetFinder
    {
        public static IHasHealth FindNearestOnScreenEnemy(
            Vector3 origin,
            int facingSign,
            GameObject owner,
            Camera viewCamera,
            float screenEdgeMargin)
        {
            var facing = facingSign < 0 ? -1f : 1f;
            var margin = Mathf.Abs(screenEdgeMargin);
            var self = ResolveSelf(owner);
            var candidates = Object.FindObjectsByType<HealthBehaviour>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);

            IHasHealth best = null;
            var bestDistanceSq = float.MaxValue;
            for (var i = 0; i < candidates.Length; i++)
            {
                var candidate = candidates[i];
                if (candidate == null || ReferenceEquals(candidate, self) || !candidate.isActiveAndEnabled)
                {
                    continue;
                }

                var health = candidate.Health;
                if (health == null || health.IsDead || health.Current.Value <= 0f)
                {
                    continue;
                }

                var position = candidate.transform.position;
                if ((position.x - origin.x) * facing < 0f)
                {
                    continue;
                }

                if (!IsOnScreen(position, viewCamera, margin))
                {
                    continue;
                }

                var distanceSq = (position - origin).sqrMagnitude;
                if (distanceSq >= bestDistanceSq)
                {
                    continue;
                }

                bestDistanceSq = distanceSq;
                best = candidate;
            }

            return best;
        }

        private static bool IsOnScreen(Vector3 worldPosition, Camera viewCamera, float margin)
        {
            if (viewCamera == null)
            {
                return true;
            }

            var viewport = viewCamera.WorldToViewportPoint(worldPosition);
            return viewport.z > 0f
                && viewport.x >= -margin
                && viewport.x <= 1f + margin
                && viewport.y >= 0f
                && viewport.y <= 1f;
        }

        private static IHasHealth ResolveSelf(GameObject owner)
        {
            if (owner == null)
            {
                return null;
            }

            return owner.GetComponentInParent<IHasHealth>()
                ?? owner.GetComponentInChildren<IHasHealth>(true);
        }
    }
}
