namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    using UnityEngine;

    /// <summary>
    /// Shared length and size of the spawn warning. Every enemy in a wave uses these values.
    /// </summary>
    public static class SpawnTelegraphTiming
    {
        /// <summary>
        /// How long a pillar takes to grow until it covers the enemy. Later waves wait this long.
        /// </summary>
        public const float WarningSeconds = 2.5f;

        /// <summary>
        /// Extra delay before each later marker in a wave starts growing, so the pillars
        /// do not scale in unison. The first marker has no extra delay.
        /// </summary>
        public const float StaggerSeconds = 0.15f;

        /// <summary>
        /// How long the circle and pillar take to fade after the enemy appears inside them.
        /// </summary>
        public const float FadeSeconds = 0.5f;

        /// <summary>
        /// Ground disc diameter. Wide enough that a patrol enemy stands inside it.
        /// </summary>
        public const float CircleDiameter = 1.5f;

        /// <summary>
        /// Thickness of the ground disc.
        /// </summary>
        public const float CircleThickness = 0.08f;

        /// <summary>
        /// How far the disc sits above the marker so it does not flicker against the floor.
        /// </summary>
        public const float CircleGroundLift = 0.02f;

        /// <summary>
        /// Pillar length, from the spawn point upward. The side camera's orthographic
        /// half-height is 6.5 and a floor spawn can sit near the bottom of that frame,
        /// so a column this tall leaves the top of the screen.
        /// </summary>
        public const float PillarHeight = 16f;

        /// <summary>
        /// Cover radius used when the prefab has no active renderer or collider to measure.
        /// Matches the patrol enemy capsule.
        /// </summary>
        public const float MinimumCoverRadius = 0.35f;

        /// <summary>
        /// Largest horizontal radius of the prefab's active renderers and colliders.
        /// Inactive children, such as an attack telegraph, are ignored.
        /// </summary>
        public static float MeasureCoverRadius(GameObject prefab)
        {
            if (prefab == null)
            {
                return MinimumCoverRadius;
            }

            var radius = MinimumCoverRadius;
            var renderers = prefab.GetComponentsInChildren<Renderer>(true);
            for (var i = 0; i < renderers.Length; i++)
            {
                if (!IsAuthoredActive(renderers[i].transform, prefab.transform))
                {
                    continue;
                }

                var extents = renderers[i].bounds.extents;
                radius = Mathf.Max(radius, extents.x, extents.z);
            }

            var colliders = prefab.GetComponentsInChildren<Collider>(true);
            for (var i = 0; i < colliders.Length; i++)
            {
                if (!IsAuthoredActive(colliders[i].transform, prefab.transform))
                {
                    continue;
                }

                var extents = colliders[i].bounds.extents;
                radius = Mathf.Max(radius, extents.x, extents.z);
                radius = Mathf.Max(radius, AuthoredHorizontalRadius(colliders[i]));
            }

            return radius;
        }

        /// <summary>
        /// Horizontal reach from the collider's authored size. Prefab bounds are sometimes
        /// still zero, and an elite capsule is wider than the patrol minimum.
        /// </summary>
        private static float AuthoredHorizontalRadius(Collider collider)
        {
            if (collider is CapsuleCollider capsule)
            {
                return CapsuleHorizontalRadius(capsule);
            }

            if (collider is SphereCollider sphere)
            {
                var scale = AbsScale(sphere.transform.lossyScale);
                return sphere.radius * Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
            }

            if (collider is BoxCollider box)
            {
                var scale = AbsScale(box.transform.lossyScale);
                var extents = Vector3.Scale(box.size * 0.5f, scale);
                return Mathf.Max(extents.x, extents.z);
            }

            return 0f;
        }

        private static float CapsuleHorizontalRadius(CapsuleCollider capsule)
        {
            var scale = AbsScale(capsule.transform.lossyScale);
            var radius = capsule.radius;
            var height = Mathf.Max(capsule.height, radius * 2f);
            switch (capsule.direction)
            {
                case 0:
                    return Mathf.Max(radius * Mathf.Max(scale.y, scale.z), height * 0.5f * scale.x);
                case 2:
                    return Mathf.Max(radius * Mathf.Max(scale.x, scale.y), height * 0.5f * scale.z);
                default:
                    return radius * Mathf.Max(scale.x, scale.z);
            }
        }

        private static Vector3 AbsScale(Vector3 scale)
        {
            return new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        }

        private static bool IsAuthoredActive(Transform transform, Transform root)
        {
            var current = transform;
            while (current != null && current != root)
            {
                if (!current.gameObject.activeSelf)
                {
                    return false;
                }

                current = current.parent;
            }

            return true;
        }
    }
}
