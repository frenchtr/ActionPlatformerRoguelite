#if UNITY_EDITOR || DEBUG
using QFSW.QC;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.DebugConsole.Commands
{
    public static class TimeCommands
    {
        [Command("time.scale", "Set Time.timeScale. Warns when time is currently paused.")]
        private static string Scale(float value)
        {
            if (value < 0f)
            {
                return $"time.scale must be >= 0. Current={Time.timeScale}.";
            }

            var warning = Time.timeScale <= 0f && value > 0f
                ? " (was paused; UI overlays may set timeScale to 0 again)"
                : string.Empty;

            Time.timeScale = value;
            return $"Time.timeScale={Time.timeScale}{warning}.";
        }
    }
}
#endif
