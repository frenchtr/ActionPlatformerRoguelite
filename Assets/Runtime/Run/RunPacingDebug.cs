using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Latest pacing snapshot for the F3 overlay and the Crossroads slate.
    /// </summary>
    public static class RunPacingDebug
    {
        public static float Intensity { get; private set; }

        public static RoomPacingPortrait Portrait { get; private set; } = RoomPacingPortrait.Neutral;

        public static RoomPacingSettings Settings { get; private set; } = RoomPacingSettings.Default;

        public static void Publish(in RoomPacingPortrait portrait, RoomPacingSettings settings)
        {
            Portrait = portrait;
            Settings = settings.ResolveUnset();
            Intensity = Mathf.Clamp01(portrait.Intensity);
        }

        public static void Reset()
        {
            Intensity = 0f;
            Portrait = RoomPacingPortrait.Neutral;
            Settings = RoomPacingSettings.Default;
        }

        public static string Format(float intensity)
        {
            return $"intensity {Mathf.Clamp01(intensity):0.00}";
        }
    }
}
