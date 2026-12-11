using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.TimelineAnimation.Interpolation
{
    public sealed class Vector2Interpolator : IInterpolator<Vector2>
    {
        public static readonly Vector2Interpolator Instance = new Vector2Interpolator();

        public Vector2 Lerp(Vector2 from, Vector2 to, float t)
        {
            return Vector2.LerpUnclamped(from, to, t);
        }
    }
}
