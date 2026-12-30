#if UNITY_EDITOR || DEBUG
using System.Globalization;
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Application;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Playtest;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Commands
{
    public static class TimeCommands
    {
        private static ITimeScope fallbackScope;

        [Command("time.scale", "Print the live time scale and the speed restored when pause closes.")]
        private static string Scale()
        {
            return Describe(ResolveClock(), ResolveController());
        }

        [Command("time.scale", "Set the unpaused gameplay speed. Pause still holds the world at 0.")]
        private static string Scale(float value)
        {
            return SetScale(value, ResolveClock(), ResolveController(), ResolveSession());
        }

        internal static string SetScale(float value, TimeClock clock, UIController controller, BotSession session)
        {
            if (value < 0f)
            {
                return $"time.scale must be >= 0. Current={Format(LiveScale(clock))}.";
            }

            var wroteController = false;
            if (session != null)
            {
                wroteController = session.SetWatchTimeScale(value);
                if (controller == null || !controller.HasGameplayClock)
                {
                    controller = session.BoundController;
                }
            }

            if (controller != null && controller.HasGameplayClock)
            {
                ReleaseFallbackScope();
                controller.SetUnpausedTimeScale(value);
                wroteController = true;
            }

            if (!wroteController)
            {
                if (clock == null)
                {
                    return "Time service is not initialized.";
                }

                ApplyFallback(clock, value);
            }

            return Describe(clock, controller);
        }

        internal static string Describe(TimeClock clock, UIController controller)
        {
            var live = LiveScale(clock);
            var running = RunningScale(controller);
            return $"timeScale={Format(live)} unpaused={Format(running)}{Note(live, running)}";
        }

        internal static void ReleaseFallbackScope()
        {
            fallbackScope?.Dispose();
            fallbackScope = null;
        }

        private static void ApplyFallback(TimeClock clock, float value)
        {
            ReleaseFallbackScope();
            if (value == 1f)
            {
                return;
            }

            fallbackScope = clock.CreateScope(value);
        }

        private static float LiveScale(TimeClock clock)
        {
            return clock != null ? clock.Scale : UnityEngine.Time.timeScale;
        }

        private static float RunningScale(UIController controller)
        {
            if (controller != null && controller.HasGameplayClock)
            {
                return controller.RunningTimeScale;
            }

            if (fallbackScope is TimeScope active && active.IsActive)
            {
                return active.Scale;
            }

            return 1f;
        }

        private static string Note(float live, float running)
        {
            if (live <= 0f)
            {
                return " (paused)";
            }

            if (!Mathf.Approximately(live, running))
            {
                return " (another scope is scaling time)";
            }

            return string.Empty;
        }

        private static string Format(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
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

        private static UIController ResolveController()
        {
            var root = UnityEngine.Object.FindFirstObjectByType<UIRoot>();
            return root != null ? root.Controller : null;
        }

        private static BotSession ResolveSession()
        {
            return UnityEngine.Object.FindFirstObjectByType<BotSession>();
        }
    }
}
#endif
