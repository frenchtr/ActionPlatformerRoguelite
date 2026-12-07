using System;
using PrimeTween;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators
{
    /// <summary>
    /// One thin edge of the defense-window mark, in the outer indicator's local unit-cube space.
    /// </summary>
    public readonly struct DefenseGateEdge
    {
        public DefenseGateEdge(Vector3 localPosition, Vector3 localScale)
        {
            this.LocalPosition = localPosition;
            this.LocalScale = localScale;
        }

        public Vector3 LocalPosition { get; }

        public Vector3 LocalScale { get; }
    }

    /// <summary>
    /// Where the shared parry and timed-block window opens on a dual-layer attack indicator.
    /// The mark uses the fill's InCubic pose so it meets the fill when the scheduler opens the window.
    /// </summary>
    public static class DefenseWindowMark
    {
        /// <summary>
        /// Linear telegraph progress (0 at start, 1 at impact) where the defense window opens.
        /// Returns false when there is no window, and then <paramref name="linearStart"/> is 1.
        /// A window that covers the whole telegraph returns true with <paramref name="linearStart"/> 0.
        /// </summary>
        public static bool TryGetLinearStart(float telegraphDuration, float windowDuration, out float linearStart)
        {
            if (telegraphDuration <= 0f || windowDuration <= 0f)
            {
                linearStart = 1f;
                return false;
            }

            linearStart = 1f - Mathf.Clamp01(windowDuration / telegraphDuration);
            return true;
        }

        /// <summary>
        /// Same curve as the inner-fill progress tween.
        /// </summary>
        public static float EaseInCubic(float linearProgress)
        {
            return Easing.Evaluate(Mathf.Clamp01(linearProgress), Ease.InCubic);
        }

        /// <summary>
        /// Writes the mark's edges. Directional origins produce one leading-edge bar.
        /// <see cref="AttackIndicatorOrigin.Center"/> produces a four-edge outline.
        /// <paramref name="destination"/> must hold at least 4 edges.
        /// </summary>
        public static int EvaluateEdges(
            AttackIndicatorOrigin origin,
            float easedProgress,
            float innerStartScale,
            float thickness,
            Span<DefenseGateEdge> destination)
        {
            if (destination.Length < 4)
            {
                throw new ArgumentException("Destination must hold 4 edges.", nameof(destination));
            }

            var thin = Mathf.Clamp(thickness, 0.001f, 0.2f);
            if (origin == AttackIndicatorOrigin.Center)
            {
                AttackIndicatorGrowth.Evaluate(
                    origin,
                    easedProgress,
                    innerStartScale,
                    out var scale,
                    out _);
                var span = Mathf.Max(0.001f, scale.x);
                thin = Mathf.Min(thin, span * 0.45f);
                var half = span * 0.5f;
                destination[0] = new DefenseGateEdge(new Vector3(-half, 0f, 0f), new Vector3(thin, span, 1f));
                destination[1] = new DefenseGateEdge(new Vector3(half, 0f, 0f), new Vector3(thin, span, 1f));
                destination[2] = new DefenseGateEdge(new Vector3(0f, -half, 0f), new Vector3(span, thin, 1f));
                destination[3] = new DefenseGateEdge(new Vector3(0f, half, 0f), new Vector3(span, thin, 1f));
                return 4;
            }

            AttackIndicatorGrowth.Evaluate(origin, easedProgress, innerStartScale, out var fillScale, out var fillPosition);
            Vector3 position;
            Vector3 barScale;
            switch (origin)
            {
                case AttackIndicatorOrigin.Left:
                    position = new Vector3(fillPosition.x + (fillScale.x * 0.5f), 0f, 0f);
                    barScale = new Vector3(thin, 1f, 1f);
                    break;
                case AttackIndicatorOrigin.Right:
                    position = new Vector3(fillPosition.x - (fillScale.x * 0.5f), 0f, 0f);
                    barScale = new Vector3(thin, 1f, 1f);
                    break;
                case AttackIndicatorOrigin.Bottom:
                    position = new Vector3(0f, fillPosition.y + (fillScale.y * 0.5f), 0f);
                    barScale = new Vector3(1f, thin, 1f);
                    break;
                case AttackIndicatorOrigin.Top:
                    position = new Vector3(0f, fillPosition.y - (fillScale.y * 0.5f), 0f);
                    barScale = new Vector3(1f, thin, 1f);
                    break;
                case AttackIndicatorOrigin.Back:
                    position = new Vector3(0f, 0f, fillPosition.z + (fillScale.z * 0.5f));
                    barScale = new Vector3(1f, 1f, thin);
                    break;
                case AttackIndicatorOrigin.Forward:
                    position = new Vector3(0f, 0f, fillPosition.z - (fillScale.z * 0.5f));
                    barScale = new Vector3(1f, 1f, thin);
                    break;
                default:
                    return 0;
            }

            destination[0] = new DefenseGateEdge(position, barScale);
            return 1;
        }
    }
}
