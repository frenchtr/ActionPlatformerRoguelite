#if UNITY_EDITOR || DEBUG
using System;
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Commands
{
    public static class RunCommands
    {
        [Command("run.status", "Print run active flag and chain index.")]
        private static string Status()
        {
            if (!DebugConsolePlayerResolver.TryResolveRunController(out var controller))
            {
                return "RunController not found.";
            }

            return $"runActive={controller.RunActive} chainIndex={controller.CurrentChainIndex}.";
        }

        [Command("run.begin", "Begin a run with the controller's default starter kit.")]
        private static string Begin()
        {
            if (!DebugConsolePlayerResolver.TryResolveRunController(out var controller))
            {
                return "RunController not found.";
            }

            _ = controller.BeginRunAsync(null);
            return "BeginRunAsync invoked.";
        }

        [Command("run.recover", "Recover from death via RunDriver.")]
        private static string Recover()
        {
            if (!DebugConsolePlayerResolver.TryResolveRunController(out var controller))
            {
                return "RunController not found.";
            }

            _ = controller.RecoverFromDeathAsync();
            return "RecoverFromDeathAsync invoked.";
        }

        [Command("run.end", "Force run end. Outcome: death|victory (or 0|1).")]
        private static string End(string outcome)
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
                error = "Usage: run.end death|victory";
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
