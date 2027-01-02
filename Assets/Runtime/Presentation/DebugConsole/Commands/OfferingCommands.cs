#if UNITY_EDITOR || DEBUG
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Application.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Commands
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

        [Command("offering.open", "Open offering overlay. Optional: horde|elite|boss.")]
        private static string Open(string kind = null)
        {
            if (!DebugConsolePlayerResolver.TryResolveOfferings(out var offerings))
            {
                return "Offerings not found.";
            }

            if (string.IsNullOrWhiteSpace(kind))
            {
                offerings.EarnHand(OfferingHandKind.LevelUp);
                return "Queued/pushed default offering.";
            }

            if (string.Equals(kind, "horde", System.StringComparison.OrdinalIgnoreCase))
            {
                return offerings.EarnHand(OfferingHandKind.Horde)
                    ? "Opened horde offering."
                    : "Failed to open horde offering.";
            }

            if (string.Equals(kind, "elite", System.StringComparison.OrdinalIgnoreCase))
            {
                return offerings.EarnHand(OfferingHandKind.Elite)
                    ? "Opened elite offering."
                    : "Failed to open elite offering.";
            }

            if (string.Equals(kind, "boss", System.StringComparison.OrdinalIgnoreCase))
            {
                return offerings.EarnHand(OfferingHandKind.Boss)
                    ? "Opened boss offering."
                    : "Failed to open boss offering.";
            }

            return "Usage: offering.open [horde|elite|boss]";
        }

        [Command("offering.pick", "Pick an open offering by index (0-based).")]
        private static string Pick(int index)
        {
            if (!DebugConsolePlayerResolver.TryResolveOfferingScreen(out var screen)
                || !screen.IsShowingChoices)
            {
                return "No offering choices open. Use offering.open first.";
            }

            var picked = DebugConsolePlayerResolver.TryResolveOfferings(out var offerings)
                ? offerings.CommitChoice(index)
                : screen.TryPickChoice(index);
            return picked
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

        [Command("boon.catalog", "List boon ids. Optional text filter.")]
        private static string Catalog(string filter = null)
        {
            return BoonDebugCatalog.Describe(filter);
        }

        [Command("boon.build", "List boons taken this run.")]
        private static string Build()
        {
            if (!DebugConsolePlayerResolver.TryResolveRunEndTracker(out var tracker))
            {
                return "Run tracker not found.";
            }

            return BoonDebugGrant.DescribeBuild(tracker);
        }

        [Command("boon.add", "Grant a boon by id.")]
        private static string Add(string id)
        {
            if (!DebugConsolePlayerResolver.TryResolveRunHost(out var host))
            {
                return "Run host not found.";
            }

            if (!DebugConsolePlayerResolver.TryResolveSignalBus(out var bus))
            {
                return "Signal bus not found.";
            }

            return BoonDebugGrant.Add(host, bus, id);
        }

        [Command("boon.remove", "Remove the newest taken boon with this id and rebuild the rest.")]
        private static string Remove(string id)
        {
            if (!DebugConsolePlayerResolver.TryResolveRunHost(out var host))
            {
                return "Run host not found.";
            }

            if (!DebugConsolePlayerResolver.TryResolveRunEndTracker(out var tracker))
            {
                return "Run tracker not found.";
            }

            ReadVitalsBaselines(out var maxHp, out var maxMana);
            return BoonDebugGrant.Remove(host, tracker, id, maxHp, maxMana);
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
