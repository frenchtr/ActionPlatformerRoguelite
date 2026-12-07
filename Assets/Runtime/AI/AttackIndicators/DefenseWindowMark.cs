using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators
{
    /// <summary>
    /// One piece of the top-edge defense timer, in the outer indicator's local unit-cube space.
    /// </summary>
    public readonly struct DefenseTimerSegment
    {
        public DefenseTimerSegment(Vector3 localPosition, Vector3 localScale)
        {
            this.LocalPosition = localPosition;
            this.LocalScale = localScale;
        }

        public Vector3 LocalPosition { get; }

        public Vector3 LocalScale { get; }
    }

    /// <summary>
    /// Clock-time split of the defense timer. The wind-up is the shrinking left piece.
    /// The window is the cool-white piece on the right.
    /// </summary>
    public readonly struct DefenseTimerBand
    {
        public DefenseTimerBand(bool hasWindup, DefenseTimerSegment windup, DefenseTimerSegment window)
        {
            this.HasWindup = hasWindup;
            this.Windup = windup;
            this.Window = window;
        }

        public bool HasWindup { get; }

        public DefenseTimerSegment Windup { get; }

        public DefenseTimerSegment Window { get; }
    }

    /// <summary>
    /// Shared parry and timed-block timer drawn on the top edge of a dual-layer attack indicator.
    /// The split follows remaining clock time, so the stripe stays readable on short tells.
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
        /// Places the timer on the top edge. <paramref name="linearProgress"/> and <paramref name="windowStart"/>
        /// are clock fractions. <paramref name="worldThickness"/> is converted with
        /// <paramref name="outerWorldHeight"/> so every zone gets the same stripe.
        /// </summary>
        public static DefenseTimerBand Evaluate(
            float linearProgress,
            float windowStart,
            float worldThickness,
            float outerWorldHeight)
        {
            var height = Mathf.Max(0.0001f, Mathf.Abs(outerWorldHeight));
            var yScale = Mathf.Clamp(worldThickness, 0.02f, 0.5f) / height;
            var y = 0.5f + (yScale * 0.5f);
            var start = Mathf.Clamp01(windowStart);
            var time = Mathf.Clamp01(linearProgress);
            var hasWindup = start - time > 0.001f;
            var windup = hasWindup
                ? Segment(time, start, y, yScale)
                : default;
            return new DefenseTimerBand(hasWindup, windup, Segment(start, 1f, y, yScale));
        }

        private static DefenseTimerSegment Segment(float from, float to, float y, float yScale)
        {
            var width = Mathf.Max(0f, to - from);
            var center = ((from + to) * 0.5f) - 0.5f;
            return new DefenseTimerSegment(new Vector3(center, y, 0f), new Vector3(width, yScale, 1f));
        }
    }
}
