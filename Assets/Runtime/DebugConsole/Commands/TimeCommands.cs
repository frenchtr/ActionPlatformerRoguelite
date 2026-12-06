#if UNITY_EDITOR || DEBUG
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.DebugConsole.Commands
{
    public static class TimeCommands
    {
        [Command("time.scale", "Set gameplay time scale via TimeService. Warns when paused.")]
        private static string Scale(float value)
        {
            if (value < 0f)
            {
                return $"time.scale must be >= 0. Current={UnityEngine.Time.timeScale}.";
            }

            var time = ScriptableTimeService.Active;
            if (time == null)
            {
                return "TimeService is not loaded.";
            }

            var warning = time.IsPaused && value > 0f
                ? " (ui-pause scope still forces 0 until overlays close)"
                : string.Empty;

            if (Mathf.Approximately(value, 1f))
            {
                time.ClearScope(TimeScopeIds.Debug);
            }
            else
            {
                time.BeginScope(TimeScopeIds.Debug, value, TimeScopePriorities.Debug);
            }

            return $"Time.timeScale={UnityEngine.Time.timeScale}{warning}.";
        }
    }
}
#endif
