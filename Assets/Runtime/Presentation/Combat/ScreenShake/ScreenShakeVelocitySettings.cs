using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.ScreenShake
{
    /// <summary>
    /// Per-axis min/max ranges used to sample a random impulse velocity.
    /// Each <see cref="Vector2"/> is (min, max).
    /// </summary>
    [Serializable]
    public sealed class ScreenShakeVelocitySettings
    {
        [Tooltip("Random X velocity range (min, max).")]
        public Vector2 X = new(-0.2f, 0.2f);

        [Tooltip("Random Y velocity range (min, max).")]
        public Vector2 Y = new(-0.45f, -0.25f);

        [Tooltip("Random Z velocity range (min, max).")]
        public Vector2 Z = new(-0.05f, 0.05f);

        [Tooltip("Speed of a directional kick, before force scaling. Zero keeps the random sample.")]
        [Min(0f)]
        public float DirectionalSpeed = 1.25f;

        /// <summary>
        /// Samples a random velocity using Unity's <see cref="Random.Range(float, float)"/>.
        /// </summary>
        public Vector3 Sample()
        {
            return Sample(UnityEngine.Random.Range);
        }

        /// <summary>
        /// Samples a random velocity with an injectable range function for tests.
        /// </summary>
        public Vector3 Sample(Func<float, float, float> randomRange)
        {
            if (randomRange == null)
            {
                throw new ArgumentNullException(nameof(randomRange));
            }

            return new Vector3(
                randomRange(Min(this.X), Max(this.X)),
                randomRange(Min(this.Y), Max(this.Y)),
                randomRange(Min(this.Z), Max(this.Z)));
        }

        /// <summary>
        /// Magnitude of the sample in this box closest to the origin.
        /// </summary>
        public float NearestMagnitude()
        {
            return new Vector3(ClosestToZero(this.X), ClosestToZero(this.Y), ClosestToZero(this.Z)).magnitude;
        }

        /// <summary>
        /// Magnitude of the sample in this box farthest from the origin.
        /// </summary>
        public float FarthestMagnitude()
        {
            return new Vector3(FarthestFromZero(this.X), FarthestFromZero(this.Y), FarthestFromZero(this.Z)).magnitude;
        }

        private static float Min(Vector2 range) => Mathf.Min(range.x, range.y);

        private static float Max(Vector2 range) => Mathf.Max(range.x, range.y);

        private static float ClosestToZero(Vector2 range)
        {
            var min = Min(range);
            var max = Max(range);
            if (min > 0f)
            {
                return min;
            }

            if (max < 0f)
            {
                return max;
            }

            return 0f;
        }

        private static float FarthestFromZero(Vector2 range)
        {
            var min = Min(range);
            var max = Max(range);
            return Mathf.Abs(min) >= Mathf.Abs(max) ? min : max;
        }
    }
}
