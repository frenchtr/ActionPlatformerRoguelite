using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Shared spawn-telegraph timing and the radius that hides an enemy prefab.
    /// </summary>
    public static class SpawnTelegraphTiming
    {
        public const float WarningSeconds = 2.5f;
        public const float FadeSeconds = 0.5f;
        public const float CircleDiameter = 1.5f;
        public const float PillarHeight = 4f;
        public const float MinimumCoverRadius = 0.35f;

        /// <summary>
        /// Half the authored body width on X, and at least <see cref="MinimumCoverRadius"/>.
        /// Inactive attack markers are ignored so a hidden slash volume does not widen the pillar.
        /// </summary>
        public static float MeasureCoverRadius(GameObject prefab)
        {
            if (prefab == null)
            {
                return MinimumCoverRadius;
            }

            var cover = MinimumCoverRadius;
            var root = prefab.transform;
            var renderers = prefab.GetComponentsInChildren<Renderer>(true);
            for (var i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (!IsAuthoredActive(renderer.transform, root))
                {
                    continue;
                }

                var halfWidth = renderer.localBounds.extents.x * Mathf.Abs(renderer.transform.lossyScale.x);
                var center = renderer.transform.TransformPoint(renderer.localBounds.center);
                var offsetX = Mathf.Abs(center.x - root.position.x);
                cover = Mathf.Max(cover, offsetX + halfWidth);
            }

            var capsules = prefab.GetComponentsInChildren<CapsuleCollider>(true);
            for (var i = 0; i < capsules.Length; i++)
            {
                var capsule = capsules[i];
                if (!capsule.enabled || !IsAuthoredActive(capsule.transform, root))
                {
                    continue;
                }

                var scale = Mathf.Max(
                    Mathf.Abs(capsule.transform.lossyScale.x),
                    Mathf.Abs(capsule.transform.lossyScale.z));
                var center = capsule.transform.TransformPoint(capsule.center);
                var offsetX = Mathf.Abs(center.x - root.position.x);
                cover = Mathf.Max(cover, offsetX + (capsule.radius * scale));
            }

            return cover;
        }

        private static bool IsAuthoredActive(Transform transform, Transform root)
        {
            var current = transform;
            while (current != null)
            {
                if (!current.gameObject.activeSelf)
                {
                    return false;
                }

                if (current == root)
                {
                    return true;
                }

                current = current.parent;
            }

            return true;
        }
    }
}
