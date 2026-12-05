#if UNITY_EDITOR || DEBUG
using System;
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.DebugConsole.Commands
{
    public static class RunCommands
    {
        [Command("timescale", "Set gameplay time scale via TimeService. Warns when paused.")]
        private static string TimeScale(float value)
        {
            if (value < 0f)
            {
                return $"timescale must be >= 0. Current={UnityEngine.Time.timeScale}.";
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

        [Command("room-clear", "Publish RoomClearedSignal for the active room.")]
        private static string RoomClear()
        {
            if (!DebugConsolePlayerResolver.TryResolveActiveRoomId(out var roomId))
            {
                return "No active room id found.";
            }

            if (!DebugConsolePlayerResolver.TryResolveSignalBus(out var bus))
            {
                return "Signal bus not available.";
            }

            bus.Publish(new RoomClearedSignal { RoomId = roomId });
            return $"Published RoomClearedSignal for '{roomId}'.";
        }

        [Command("run-end", "Force run end. Outcome: death|victory (or 0|1).")]
        private static string RunEnd(string outcome)
        {
            if (!DebugConsolePlayerResolver.TryResolveRunEndTracker(out var tracker))
            {
                return "RunEndTracker not found (is a run active?).";
            }

            if (!TryParseOutcome(outcome, out var parsed, out var error))
            {
                return error;
            }

            tracker.EndRun(parsed);
            return $"RunEndTracker.EndRun({parsed}) invoked.";
        }

        private static bool TryParseOutcome(string outcome, out RunOutcome parsed, out string error)
        {
            parsed = RunOutcome.Death;
            error = null;

            if (string.IsNullOrWhiteSpace(outcome))
            {
                error = "Usage: run-end death|victory";
                return false;
            }

            if (int.TryParse(outcome, out var numeric))
            {
                if (Enum.IsDefined(typeof(RunOutcome), numeric))
                {
                    parsed = (RunOutcome)numeric;
                    return true;
                }

                error = "Outcome int must be 0 (Death) or 1 (Victory).";
                return false;
            }

            if (Enum.TryParse(outcome, ignoreCase: true, out parsed))
            {
                return true;
            }

            error = "Outcome must be death|victory (or 0|1).";
            return false;
        }
    }
}
#endif
