using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators
{
    /// <summary>
    /// Local scale/position for an inner fill growing from a chosen outer-hitbox origin.
    /// Assumes a unit cube parent whose mesh spans local [-0.5, 0.5] on each axis.
    /// </summary>
    public static class AttackIndicatorGrowth
    {
        public static void Evaluate(
            AttackIndicatorOrigin origin,
            float progress,
            float innerStartScale,
            out Vector3 localScale,
            out Vector3 localPosition)
        {
            var t = Mathf.Lerp(innerStartScale, 1f, Mathf.Clamp01(progress));

            switch (origin)
            {
                case AttackIndicatorOrigin.Left:
                    localScale = new Vector3(t, 1f, 1f);
                    localPosition = new Vector3(0.5f * (t - 1f), 0f, 0f);
                    break;
                case AttackIndicatorOrigin.Right:
                    localScale = new Vector3(t, 1f, 1f);
                    localPosition = new Vector3(0.5f * (1f - t), 0f, 0f);
                    break;
                case AttackIndicatorOrigin.Bottom:
                    localScale = new Vector3(1f, t, 1f);
                    localPosition = new Vector3(0f, 0.5f * (t - 1f), 0f);
                    break;
                case AttackIndicatorOrigin.Top:
                    localScale = new Vector3(1f, t, 1f);
                    localPosition = new Vector3(0f, 0.5f * (1f - t), 0f);
                    break;
                case AttackIndicatorOrigin.Back:
                    localScale = new Vector3(1f, 1f, t);
                    localPosition = new Vector3(0f, 0f, 0.5f * (t - 1f));
                    break;
                case AttackIndicatorOrigin.Forward:
                    localScale = new Vector3(1f, 1f, t);
                    localPosition = new Vector3(0f, 0f, 0.5f * (1f - t));
                    break;
                case AttackIndicatorOrigin.Center:
                default:
                    localScale = Vector3.one * t;
                    localPosition = Vector3.zero;
                    break;
            }
        }

        /// <summary>
        /// Horizontal attacks that travel with facing: grow from the opposite side (the source).
        /// Facing +X (right) grows from Left; facing -X grows from Right.
        /// </summary>
        public static AttackIndicatorOrigin FromHorizontalFacing(int facingSign)
        {
            return facingSign >= 0 ? AttackIndicatorOrigin.Left : AttackIndicatorOrigin.Right;
        }
    }
}
