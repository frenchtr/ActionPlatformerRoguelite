using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Interpolation
{
    public sealed class QuaternionInterpolator : IInterpolator<Quaternion>
    {
        public static readonly QuaternionInterpolator Instance = new QuaternionInterpolator();

        public Quaternion Lerp(Quaternion from, Quaternion to, float t)
        {
            return Quaternion.SlerpUnclamped(from, to, t);
        }
    }
}
