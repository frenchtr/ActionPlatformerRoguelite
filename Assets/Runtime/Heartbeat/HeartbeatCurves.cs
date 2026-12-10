using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Heartbeat
{
    /// <summary>
    /// Health percent (0 empty, 1 full) mapped onto the beat. Key times evaluate exactly.
    /// </summary>
    public static class HeartbeatCurves
    {
        public const float FallbackInToOutSeconds = 0.16f;

        public const float FallbackRestSeconds = 0.75f;

        /// <summary>
        /// Silent from half health up, full volume at empty. Matches the vignette, which stays clear until half.
        /// </summary>
        public static AnimationCurve VolumeByHealth()
        {
            return new AnimationCurve(
                new Keyframe(0f, 1f, -2f, -2f),
                new Keyframe(0.5f, 0f, -2f, 0f),
                new Keyframe(1f, 0f, 0f, 0f));
        }

        /// <summary>
        /// Seconds between an In and its Out. Tight when empty, wider as health recovers.
        /// </summary>
        public static AnimationCurve InToOutSecondsByHealth()
        {
            return new AnimationCurve(
                new Keyframe(0f, 0.08f, 0.2f, 0.2f),
                new Keyframe(0.5f, 0.18f, 0.2f, 0.24f),
                new Keyframe(1f, 0.3f, 0.24f, 0.24f));
        }

        /// <summary>
        /// Seconds of silence after an Out before the next In.
        /// </summary>
        public static AnimationCurve RestSecondsByHealth()
        {
            return new AnimationCurve(
                new Keyframe(0f, 0.24f, 1.32f, 1.32f),
                new Keyframe(0.5f, 0.9f, 1.32f, 1.2f),
                new Keyframe(1f, 1.5f, 1.2f, 1.2f));
        }

        public static float EvaluateVolume(AnimationCurve curve, float healthPercentage)
        {
            if (curve == null || curve.length == 0)
            {
                return 0f;
            }

            return Mathf.Clamp01(curve.Evaluate(Mathf.Clamp01(healthPercentage)));
        }

        public static float EvaluateSeconds(AnimationCurve curve, float healthPercentage, float fallback)
        {
            var seconds = fallback;
            if (curve != null && curve.length > 0)
            {
                seconds = curve.Evaluate(Mathf.Clamp01(healthPercentage));
            }

            return Mathf.Max(HeartbeatClock.MinimumPhaseSeconds, seconds);
        }
    }
}
