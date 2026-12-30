using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Interpolation
{
    public sealed class FloatInterpolator : IInterpolator<float>
    {
        public static readonly FloatInterpolator Instance = new FloatInterpolator();

        public float Lerp(float from, float to, float t)
        {
            return Mathf.LerpUnclamped(from, to, t);
        }
    }
}
