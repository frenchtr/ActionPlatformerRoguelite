using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Latest pacing snapshot for the F3 overlay and the Crossroads slate.
    /// </summary>
    public static class RunPacingDebug
    {
        public static float Intensity { get; private set; }

        public static float Tension { get; private set; }

        public static float Fatigue { get; private set; }

        public static RoomPacingPortrait Portrait { get; private set; } = RoomPacingPortrait.Neutral;

        public static RoomPacingSettings Settings { get; private set; } = RoomPacingSettings.Default;

        public static void Publish(in RoomPacingPortrait portrait, RoomPacingSettings settings)
        {
            Portrait = portrait;
            Settings = settings.ResolveUnset();
            Intensity = Mathf.Clamp01(portrait.Intensity);
            Tension = Mathf.Clamp01(portrait.Tension);
            Fatigue = Mathf.Clamp01(portrait.Fatigue);
        }

        public static void Reset()
        {
            Intensity = 0f;
            Tension = 0f;
            Fatigue = 0f;
            Portrait = RoomPacingPortrait.Neutral;
            Settings = RoomPacingSettings.Default;
        }

        public static string Format(float intensity)
        {
            return $"intensity {Mathf.Clamp01(intensity):0.00}";
        }

        public static string FormatTension(float tension)
        {
            return $"tension {Mathf.Clamp01(tension):0.00}";
        }

        public static string FormatFatigue(float fatigue)
        {
            return $"fatigue {Mathf.Clamp01(fatigue):0.00}";
        }

        public static string FormatReadings(in RoomPacingPortrait portrait)
        {
            var last = portrait.HasLastRoom ? portrait.LastRoomType.ToString() : "none";
            return $"health {Mathf.Clamp01(portrait.HealthFraction):0.00}"
                + $" · mana {Mathf.Clamp01(portrait.ManaFraction):0.00}"
                + $" · gold {Mathf.Max(0, portrait.Gold)}"
                + $" · fights {Mathf.Max(0, portrait.ConsecutiveFights)}"
                + $" · last {last}";
        }
    }
}
