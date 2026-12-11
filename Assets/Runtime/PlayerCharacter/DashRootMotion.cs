using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Scales a dash clip's root track so its horizontal travel stays
    /// <c>DashSpeed * Duration</c>. The clip supplies the shape; the module supplies the distance.
    /// </summary>
    public static class DashRootMotion
    {
        public const float DeltaEpsilon = 0.0001f;

        public static float HorizontalSpeed(AnimationClip clip)
        {
            if (clip == null)
            {
                return 0f;
            }

            var speed = clip.averageSpeed;
            return Mathf.Max(Mathf.Abs(speed.x), Mathf.Abs(speed.z));
        }

        public static float HorizontalDistance(AnimationClip clip)
        {
            if (clip == null || clip.length <= 0f)
            {
                return 0f;
            }

            return HorizontalSpeed(clip) * clip.length;
        }

        public static float Scale(float dashSpeed, float duration, float authoredDistance)
        {
            if (authoredDistance <= DeltaEpsilon)
            {
                return 0f;
            }

            return dashSpeed * Mathf.Max(0f, duration) / authoredDistance;
        }

        /// <summary>
        /// Maps a local-forward root delta onto world X. Returns false when this tick has
        /// no usable delta, so the caller keeps the constant dash speed.
        /// </summary>
        public static bool TryVelocityX(
            float localForwardDelta,
            float deltaTime,
            int facingSign,
            float scale,
            out float velocityX)
        {
            velocityX = 0f;
            if (deltaTime <= 0f || scale <= 0f || Mathf.Abs(localForwardDelta) <= DeltaEpsilon)
            {
                return false;
            }

            var sign = facingSign < 0 ? -1f : 1f;
            velocityX = sign * scale * localForwardDelta / deltaTime;
            return true;
        }
    }
}
