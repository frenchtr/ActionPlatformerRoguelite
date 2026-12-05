using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.ScreenShake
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

        private static float Min(Vector2 range) => Mathf.Min(range.x, range.y);

        private static float Max(Vector2 range) => Mathf.Max(range.x, range.y);
    }
}
