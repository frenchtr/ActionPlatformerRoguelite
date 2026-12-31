using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Interpolation
{
    public sealed class Vector3Interpolator : IInterpolator<Vector3>
    {
        public static readonly Vector3Interpolator Instance = new Vector3Interpolator();

        public Vector3 Lerp(Vector3 from, Vector3 to, float t)
        {
            return Vector3.LerpUnclamped(from, to, t);
        }
    }
}
