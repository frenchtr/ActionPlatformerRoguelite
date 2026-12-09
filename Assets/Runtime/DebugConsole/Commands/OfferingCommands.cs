#if UNITY_EDITOR || DEBUG
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.DebugConsole.Commands
{
    public static class OfferingCommands
    {
        [Command("offering.status", "Describe open offering choices.")]
        private static string Status()
        {
            if (!DebugConsolePlayerResolver.TryResolveOfferingScreen(out var screen))
            {
                return "Offering screen not found.";
            }

            return screen.IsShowingChoices
                ? screen.DescribeOpenChoices()
                : "No offering choices open.";
        }

        [Command("offering.open", "Open offering overlay. Optional: elite|boss.")]
        private static string Open(string kind = null)
        {
            if (!DebugConsolePlayerResolver.TryResolveUiService(out var ui) || !ui.IsBound)
            {
                return "UIService not bound.";
            }

            if (string.IsNullOrWhiteSpace(kind))
            {
                if (!DebugConsolePlayerResolver.TryResolveUiRoot(out var root))
                {
                    return "UIRoot not found for default offering push.";
                }

                root.PushOffering();
                return "Queued/pushed default offering.";
            }

            if (string.Equals(kind, "elite", System.StringComparison.OrdinalIgnoreCase))
            {
                return ui.PushEliteOffering()
                    ? "Opened elite offering."
                    : "Failed to open elite offering.";
            }

            if (string.Equals(kind, "boss", System.StringComparison.OrdinalIgnoreCase))
            {
                return ui.PushBossOffering()
                    ? "Opened boss offering."
                    : "Failed to open boss offering.";
            }

            return "Usage: offering.open [elite|boss]";
        }

        [Command("offering.pick", "Pick an open offering by index (0-based).")]
        private static string Pick(int index)
        {
            if (!DebugConsolePlayerResolver.TryResolveOfferingScreen(out var screen)
                || !screen.IsShowingChoices)
            {
                return "No offering choices open. Use offering.open first.";
            }

            return screen.TryPickChoice(index)
                ? $"Picked offering index {index}."
                : $"Pick failed for index {index}. {screen.DescribeOpenChoices()}";
        }

        [Command("offering.close", "Close open offering choices / overlay.")]
        private static string Close()
        {
            if (!DebugConsolePlayerResolver.TryResolveOfferingScreen(out var screen))
            {
                return "Offering screen not found.";
            }

            screen.CloseOpenChoices();
            if (DebugConsolePlayerResolver.TryResolveUiService(out var ui) && ui.IsBound)
            {
                ui.PopOverlay(screen);
                ui.NotifyOfferingClosed();
            }

            return "Offering closed.";
        }

        [Command("offering.catalog", "List offering ids. Optional text filter.")]
        private static string Catalog(string filter = null)
        {
            return OfferingDebugCatalog.Describe(filter);
        }

        [Command("offering.build", "List offerings taken this run.")]
        private static string Build()
        {
            if (!DebugConsolePlayerResolver.TryResolveRunEndTracker(out var tracker))
            {
                return "Run tracker not found.";
            }

            return OfferingDebugGrant.DescribeBuild(tracker);
        }

        [Command("offering.add", "Grant an offering by id.")]
        private static string Add(string id)
        {
            if (!DebugConsolePlayerResolver.TryResolveOfferingHost(out var host))
            {
                return "Offering host not found.";
            }

            if (!DebugConsolePlayerResolver.TryResolveSignalBus(out var bus))
            {
                return "Signal bus not found.";
            }

            return OfferingDebugGrant.Add(host, bus, id);
        }

        [Command("offering.remove", "Remove the newest taken offering with this id and rebuild the rest.")]
        private static string Remove(string id)
        {
            if (!DebugConsolePlayerResolver.TryResolveOfferingHost(out var host))
            {
                return "Offering host not found.";
            }

            if (!DebugConsolePlayerResolver.TryResolveRunEndTracker(out var tracker))
            {
                return "Run tracker not found.";
            }

            ReadVitalsBaselines(out var maxHp, out var maxMana);
            return OfferingDebugGrant.Remove(host, tracker, id, maxHp, maxMana);
        }

        private static void ReadVitalsBaselines(out float maxHp, out float maxMana)
        {
            maxHp = -1f;
            maxMana = -1f;
            var bootstrap = Object.FindAnyObjectByType<RunMetaBootstrap>();
            if (bootstrap != null && bootstrap.TryGetVitalsBaselines(out var hp, out var mana))
            {
                maxHp = hp;
                maxMana = mana;
            }
        }
    }
}
#endif
