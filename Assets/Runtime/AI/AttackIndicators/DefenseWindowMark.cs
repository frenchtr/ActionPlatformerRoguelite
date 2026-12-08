using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators
{
    /// <summary>
    /// Top-edge timer for the shared parry and timed-block beat.
    /// The left piece shrinks across the wind-up. The cool-white right piece is the press and stays put.
    /// </summary>
    public static class DefenseWindowMark
    {
        public const float DefaultStripeThickness = 0.12f;

        public static readonly Color WindowColor = new(0.82f, 0.95f, 1f, 0.95f);

        public struct Layout
        {
            public bool HasBand;

            public float WindowStart;

            public float WindowFraction;

            public bool HasWindup;

            public bool HasWindow;

            public Vector3 WindupCenter;

            public Vector3 WindupSize;

            public Vector3 WindowCenter;

            public Vector3 WindowSize;

            public float StripeThickness;

            public bool InnerUsesWindowColor;
        }

        /// <summary>
        /// Linear telegraph progress where the press opens. A window that covers the tell starts at 0.
        /// </summary>
        public static float WindowStart(float telegraphDuration, float windowDuration)
        {
            if (windowDuration <= 0f)
            {
                return 1f;
            }

            if (telegraphDuration <= 0f)
            {
                return 0f;
            }

            return 1f - Mathf.Clamp01(windowDuration / telegraphDuration);
        }

        public static Layout Evaluate(
            Vector3 worldCenter,
            Vector3 zoneSize,
            float telegraphDuration,
            float windowDuration,
            float progress,
            float stripeThickness)
        {
            var thickness = stripeThickness > 0f ? stripeThickness : DefaultStripeThickness;
            var start = WindowStart(telegraphDuration, windowDuration);
            var fraction = windowDuration <= 0f
                ? 0f
                : telegraphDuration <= 0f
                    ? 1f
                    : Mathf.Clamp01(windowDuration / telegraphDuration);
            var hasBand = windowDuration > 0f;
            var clamped = Mathf.Clamp01(progress);
            var width = Mathf.Max(0f, zoneSize.x);
            var left = worldCenter.x - width * 0.5f;
            var bandCenterY = worldCenter.y + zoneSize.y * 0.5f + thickness * 0.5f;
            var hasWindup = hasBand && start > 0f && clamped < start;
            var hasWindow = hasBand && fraction > 0f;

            var windupCenter = Vector3.zero;
            var windupSize = Vector3.zero;
            if (hasWindup)
            {
                var windupLeft = left + clamped * width;
                var windupRight = left + start * width;
                var windupWidth = windupRight - windupLeft;
                if (windupWidth <= 0.0001f)
                {
                    hasWindup = false;
                }
                else
                {
                    windupSize = new Vector3(windupWidth, thickness, 0f);
                    windupCenter = new Vector3((windupLeft + windupRight) * 0.5f, bandCenterY, worldCenter.z);
                }
            }

            var windowCenter = Vector3.zero;
            var windowSize = Vector3.zero;
            if (hasWindow)
            {
                var windowLeft = left + start * width;
                var windowRight = left + width;
                var windowWidth = windowRight - windowLeft;
                if (windowWidth <= 0.0001f)
                {
                    hasWindow = false;
                }
                else
                {
                    windowSize = new Vector3(windowWidth, thickness, 0f);
                    windowCenter = new Vector3((windowLeft + windowRight) * 0.5f, bandCenterY, worldCenter.z);
                }
            }

            return new Layout
            {
                HasBand = hasBand && (hasWindup || hasWindow),
                WindowStart = start,
                WindowFraction = fraction,
                HasWindup = hasWindup,
                HasWindow = hasWindow,
                WindupCenter = windupCenter,
                WindupSize = windupSize,
                WindowCenter = windowCenter,
                WindowSize = windowSize,
                StripeThickness = thickness,
                InnerUsesWindowColor = hasBand && clamped >= start,
            };
        }
    }
}
