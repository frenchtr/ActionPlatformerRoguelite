using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Fall curve for Skyfall. Speed grows exponentially:
    /// <c>v(t) = v0 * e^(accel * t / v0)</c>. Distance covered is
    /// <c>(v0^2 / accel) * (e^(accel * t / v0) - 1)</c>.
    /// </summary>
    public static class SkyfallPlunge
    {
        public static float Distance(float elapsed, float startSpeed, float acceleration)
        {
            elapsed = Mathf.Max(0f, elapsed);
            var v0 = Mathf.Max(0.01f, startSpeed);
            var a = Mathf.Max(0.0001f, acceleration);
            return (v0 * v0 / a) * (Mathf.Exp(a * elapsed / v0) - 1f);
        }

        public static bool HasLanded(float height, float elapsed, float startSpeed, float acceleration)
        {
            return Distance(elapsed, startSpeed, acceleration) >= Mathf.Max(0f, height);
        }

        public static float HeightRemaining(float height, float elapsed, float startSpeed, float acceleration)
        {
            return Mathf.Max(0f, Mathf.Max(0f, height) - Distance(elapsed, startSpeed, acceleration));
        }
    }
}
