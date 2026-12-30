#if UNITY_EDITOR || DEBUG
using System.Text;
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Commands
{
    public static class MetaCommands
    {
        [Command("meta.currency.add", "Add meta-progression currency (persists via MetaProgressionService).")]
        private static string CurrencyAdd(int amount)
        {
            if (!DebugConsolePlayerResolver.TryResolveMetaCurrencyWallet(out var wallet))
            {
                return "Meta currency wallet not found (is ApplicationManager initialized?).";
            }

            if (amount <= 0)
            {
                return $"Amount must be > 0. Balance={wallet.Balance}.";
            }

            wallet.Add(amount);
            return $"Added {amount} meta currency. Balance={wallet.Balance}.";
        }

        [Command("meta.currency.set", "Set meta-progression currency exactly (0 resets). Persists via MetaProgressionService.")]
        private static string CurrencySet(int amount)
        {
            if (!DebugConsolePlayerResolver.TryResolveMetaCurrencyWallet(out var wallet))
            {
                return "Meta currency wallet not found (is ApplicationManager initialized?).";
            }

            if (amount < 0)
            {
                return $"Amount must be >= 0. Balance={wallet.Balance}.";
            }

            wallet.ResetBalance();
            if (amount > 0)
            {
                wallet.Add(amount);
            }

            return $"Meta currency set to {wallet.Balance}.";
        }

        [Command("meta.upgrades.reset", "Clear all owned meta upgrades (persists; does not refund currency).")]
        private static string UpgradesReset()
        {
            if (!DebugConsolePlayerResolver.TryResolveMetaProgressionService(out var meta))
            {
                return "Meta progression service not found (is ApplicationManager initialized?).";
            }

            meta.ClearOwnedUpgrades();
            return "Owned meta upgrades cleared.";
        }

        [Command("meta.upgrades.status", "List owned meta upgrades and catalog ids.")]
        private static string UpgradesStatus()
        {
            if (!DebugConsolePlayerResolver.TryResolveMetaProgressionService(out var meta))
            {
                return "Meta progression service not found.";
            }

            var sb = new StringBuilder();
            sb.Append("owned:");
            var anyOwned = false;
            if (meta.Upgrades != null)
            {
                for (var i = 0; i < meta.Upgrades.Count; i++)
                {
                    var upgrade = meta.Upgrades[i];
                    if (upgrade == null || !meta.Owns(upgrade.Id))
                    {
                        continue;
                    }

                    anyOwned = true;
                    sb.Append(' ').Append(upgrade.Id);
                }
            }

            if (!anyOwned)
            {
                sb.Append(" (none)");
            }

            sb.Append(" | catalog:");
            if (meta.Upgrades == null || meta.Upgrades.Count == 0)
            {
                sb.Append(" (none)");
            }
            else
            {
                for (var i = 0; i < meta.Upgrades.Count; i++)
                {
                    var upgrade = meta.Upgrades[i];
                    if (upgrade == null)
                    {
                        continue;
                    }

                    sb.Append(' ').Append(upgrade.Id).Append('(').Append(upgrade.Cost).Append(')');
                }
            }

            return sb.ToString();
        }

        [Command("meta.upgrades.purchase", "Purchase a meta upgrade by id (spends currency).")]
        private static string UpgradesPurchase(string id)
        {
            if (!DebugConsolePlayerResolver.TryResolveMetaProgressionService(out var meta))
            {
                return "Meta progression service not found.";
            }

            if (!DebugConsolePlayerResolver.TryFindMetaUpgrade(id, out var upgrade))
            {
                return $"Meta upgrade '{id}' not found.";
            }

            return meta.TryPurchase(upgrade)
                ? $"Purchased meta upgrade '{upgrade.Id}'."
                : $"Purchase failed for '{upgrade.Id}' (owned or can't afford).";
        }

        [Command("meta.upgrades.grant", "Grant a meta upgrade by id without spending currency.")]
        private static string UpgradesGrant(string id)
        {
            if (!DebugConsolePlayerResolver.TryResolveMetaProgressionService(out var meta))
            {
                return "Meta progression service not found.";
            }

            if (!DebugConsolePlayerResolver.TryFindMetaUpgrade(id, out var upgrade))
            {
                return $"Meta upgrade '{id}' not found.";
            }

            return meta.TryGrant(upgrade)
                ? $"Granted meta upgrade '{upgrade.Id}'."
                : $"Grant failed for '{upgrade.Id}' (already owned?).";
        }

        [Command("meta.save", "Force-save meta progression.")]
        private static string Save()
        {
            if (!DebugConsolePlayerResolver.TryResolveMetaProgressionService(out var meta))
            {
                return "Meta progression service not found.";
            }

            meta.Save();
            return "Meta progression saved.";
        }
    }
}
#endif
