#if UNITY_EDITOR || DEBUG
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.DebugConsole.Commands
{
    public static class TimeCommands
    {
        private static ITimeScope debugScope;

        [Command("time.scale", "Set a debug scope on the gameplay clock. A pause scope of 0 still wins.")]
        private static string Scale(float value)
        {
            var clock = ResolveClock();
            if (value < 0f)
            {
                var current = clock != null ? clock.Scale : UnityEngine.Time.timeScale;
                return $"time.scale must be >= 0. Current={current}.";
            }

            if (clock == null)
            {
                return "Time service is not initialized.";
            }

            if (value == 1f)
            {
                debugScope?.Dispose();
                debugScope = null;
            }
            else if (debugScope is TimeScope active && active.IsActive)
            {
                debugScope.SetScale(value);
            }
            else
            {
                debugScope?.Dispose();
                debugScope = clock.CreateScope(value);
            }

            var warning = value > 0f && clock.Scale <= 0f
                ? " (pause scope is 0, so the gameplay product stays 0)"
                : string.Empty;
            return $"Time.timeScale={clock.Scale}{warning}.";
        }

        private static TimeClock ResolveClock()
        {
            var service = ApplicationManager.Instance != null ? ApplicationManager.Instance.Service : null;
            if (service?.Time == null)
            {
                return null;
            }

            service.Time.Initialize();
            return service.Time.Gameplay;
        }
    }
}
#endif
