using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar
{
    public static class XpOrbPath
    {
        public static Vector2 Quadratic(Vector2 start, Vector2 control, Vector2 end, float t)
        {
            t = Mathf.Clamp01(t);
            var remain = 1f - t;
            return (remain * remain * start) + (2f * remain * t * control) + (t * t * end);
        }

        public static Vector2 Control(Vector2 start, Vector2 end, float arcHeight)
        {
            return ((start + end) * 0.5f) + (Vector2.up * arcHeight);
        }
    }
}
