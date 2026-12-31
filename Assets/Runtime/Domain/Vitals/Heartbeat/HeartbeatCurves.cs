using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Heartbeat
{
    /// <summary>
    /// Health percent (0 empty, 1 full) mapped onto the beat. Key times evaluate exactly.
    /// </summary>
    public static class HeartbeatCurves
    {
        /// <summary>Seconds between In and Out when <see cref="InToOutByHealth"/> is 1.</summary>
        public const float DefaultInToOutSeconds = 0.3f;

        /// <summary>Seconds of rest when <see cref="RestByHealth"/> is 1.</summary>
        public const float DefaultRestSeconds = 1.5f;

        public const float FallbackInToOutSeconds = 0.16f;

        public const float FallbackRestSeconds = 0.75f;

        /// <summary>
        /// Silent from half health up, full volume at empty. Already 0 to 1, so it has no separate scalar.
        /// </summary>
        public static AnimationCurve VolumeByHealth()
        {
            return new AnimationCurve(
                new Keyframe(0f, 1f, -2f, -2f),
                new Keyframe(0.5f, 0f, -2f, 0f),
                new Keyframe(1f, 0f, 0f, 0f));
        }

        /// <summary>
        /// Normalized gap between an In and its Out. 0 is no gap. 1 is <see cref="DefaultInToOutSeconds"/>.
        /// Empty health is 0.08 seconds. Half health is 0.18 seconds.
        /// </summary>
        public static AnimationCurve InToOutByHealth()
        {
            const float scale = DefaultInToOutSeconds;
            return new AnimationCurve(
                new Keyframe(0f, 0.08f / scale, 0.2f / scale, 0.2f / scale),
                new Keyframe(0.5f, 0.18f / scale, 0.2f / scale, 0.24f / scale),
                new Keyframe(1f, 1f, 0.24f / scale, 0.24f / scale));
        }

        /// <summary>
        /// Normalized rest after an Out. 0 is no rest. 1 is <see cref="DefaultRestSeconds"/>.
        /// Empty health is 0.24 seconds. Half health is 0.9 seconds.
        /// </summary>
        public static AnimationCurve RestByHealth()
        {
            const float scale = DefaultRestSeconds;
            return new AnimationCurve(
                new Keyframe(0f, 0.24f / scale, 1.32f / scale, 1.32f / scale),
                new Keyframe(0.5f, 0.9f / scale, 1.32f / scale, 1.2f / scale),
                new Keyframe(1f, 1f, 1.2f / scale, 1.2f / scale));
        }

        public static float EvaluateVolume(AnimationCurve curve, float healthPercentage)
        {
            if (curve == null || curve.length == 0)
            {
                return 0f;
            }

            return Mathf.Clamp01(curve.Evaluate(Mathf.Clamp01(healthPercentage)));
        }

        /// <summary>
        /// <paramref name="normalized"/> is 0 to 1. The result is that sample times <paramref name="secondsAtFull"/>.
        /// A missing curve uses <paramref name="fallback"/> as seconds.
        /// </summary>
        public static float EvaluateSeconds(
            AnimationCurve normalized,
            float healthPercentage,
            float secondsAtFull,
            float fallback)
        {
            if (normalized == null || normalized.length == 0)
            {
                return Mathf.Max(HeartbeatClock.MinimumPhaseSeconds, fallback);
            }

            var unit = Mathf.Clamp01(normalized.Evaluate(Mathf.Clamp01(healthPercentage)));
            var seconds = unit * Mathf.Max(0f, secondsAtFull);
            return Mathf.Max(HeartbeatClock.MinimumPhaseSeconds, seconds);
        }
    }
}
