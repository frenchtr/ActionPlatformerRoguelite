#if UNITY_EDITOR || DEBUG
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.DebugConsole.Commands
{
    public static class EconomyCommands
    {
        [Command("gold-add", "Add gold to the in-run wallet.")]
        private static string GoldAdd(int amount)
        {
            if (!DebugConsolePlayerResolver.TryResolveGoldWallet(out var wallet))
            {
                return "Gold wallet not found (is Gameplay loaded?).";
            }

            if (amount <= 0)
            {
                return $"Amount must be > 0. Balance={wallet.Balance}.";
            }

            wallet.Add(amount);
            return $"Added {amount} gold. Balance={wallet.Balance}.";
        }

        [Command("gold-set", "Set the in-run gold balance exactly.")]
        private static string GoldSet(int amount)
        {
            if (!DebugConsolePlayerResolver.TryResolveGoldWallet(out var wallet))
            {
                return "Gold wallet not found (is Gameplay loaded?).";
            }

            if (amount < 0)
            {
                return $"Amount must be >= 0. Balance={wallet.Balance}.";
            }

            wallet.Reset();
            if (amount > 0)
            {
                wallet.Add(amount);
            }

            return $"Gold set to {wallet.Balance}.";
        }

        [Command("meta-add", "Add meta-progression currency (persists via MetaProgressionService).")]
        private static string MetaAdd(int amount)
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

        [Command("meta-set", "Set meta-progression currency exactly (0 resets). Persists via MetaProgressionService.")]
        private static string MetaSet(int amount)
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

        [Command("meta-upgrades-reset", "Clear all owned meta upgrades (persists; does not refund currency).")]
        private static string MetaUpgradesReset()
        {
            if (!DebugConsolePlayerResolver.TryResolveMetaProgressionService(out var meta))
            {
                return "Meta progression service not found (is ApplicationManager initialized?).";
            }

            meta.ClearOwnedUpgrades();
            return "Owned meta upgrades cleared.";
        }

        [Command("xp-gain", "Grant experience to the player.")]
        private static string XpGain(float amount)
        {
            if (!DebugConsolePlayerResolver.TryResolvePlayerExperience(out var experience))
            {
                return "Player experience not found.";
            }

            if (amount <= 0f)
            {
                return $"Amount must be > 0. Level={experience.Level}.";
            }

            experience.Gain(null, amount);
            return
                $"Gained {amount:0} XP. Level={experience.Level} " +
                $"xp={experience.Current.Value:0}/{experience.Required.Value:0}.";
        }
    }
}
#endif
