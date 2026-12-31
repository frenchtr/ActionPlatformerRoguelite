using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.FloatingText
{
    /// <summary>
    /// Feet-origin body top, then the HUD's world-to-screen canvas mapping.
    /// </summary>
    public static class FloatingTextProjection
    {
        public const float DefaultHeadClearance = 0.25f;

        /// <summary>
        /// World point just above the capsule crown. Character roots sit at the feet,
        /// so this is <c>center.y + height / 2</c> in the transform, plus clearance.
        /// </summary>
        public static bool TryHeadWorldPoint(
            Transform transform,
            CapsuleCollider capsule,
            float clearance,
            out Vector3 world)
        {
            world = default;
            if (transform == null || capsule == null)
            {
                return false;
            }

            var localTop = capsule.center + Vector3.up * (capsule.height * 0.5f);
            world = transform.TransformPoint(localTop) + Vector3.up * clearance;
            return true;
        }

        public static bool IsOnScreen(Vector3 viewport)
        {
            return viewport.z > 0f
                && viewport.x >= 0f
                && viewport.x <= 1f
                && viewport.y >= 0f
                && viewport.y <= 1f;
        }

        /// <summary>
        /// Same center-anchored mapping as <c>RemainingEnemyIndicator.ScreenToCanvasCenter</c>.
        /// </summary>
        public static Vector2 ScreenToCanvasCenter(Vector3 screenPoint, Vector2 screenSize, Vector2 canvasSize)
        {
            if (screenSize.x <= 0f || screenSize.y <= 0f || canvasSize.x < 1f || canvasSize.y < 1f)
            {
                return Vector2.zero;
            }

            return new Vector2(
                ((screenPoint.x / screenSize.x) - 0.5f) * canvasSize.x,
                ((screenPoint.y / screenSize.y) - 0.5f) * canvasSize.y);
        }
    }
}
