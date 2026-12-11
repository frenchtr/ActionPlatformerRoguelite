using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.TimelineAnimation.Interpolation
{
    public sealed class ColorInterpolator : IInterpolator<Color>
    {
        public static readonly ColorInterpolator Instance = new ColorInterpolator();

        public Color Lerp(Color from, Color to, float t)
        {
            return Color.LerpUnclamped(from, to, t);
        }
    }
}
