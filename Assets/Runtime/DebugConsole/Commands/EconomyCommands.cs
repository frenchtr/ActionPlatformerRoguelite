#if UNITY_EDITOR || DEBUG
using QFSW.QC;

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
