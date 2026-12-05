#if UNITY_EDITOR || DEBUG
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.DebugConsole.Commands
{
    public static class PlayerCommands
    {
        [Command("player-status", "Print player HP, god mode, gold, and XP.")]
        private static string PlayerStatus()
        {
            if (!DebugConsolePlayerResolver.TryResolvePlayerHealth(out var health))
            {
                return "Player health not found.";
            }

            DebugConsolePlayerResolver.TryResolveGoldWallet(out var wallet);
            DebugConsolePlayerResolver.TryResolvePlayerExperience(out var experience);

            var gold = wallet != null ? wallet.Balance.ToString() : "n/a";
            var xp = experience != null
                ? $"level={experience.Level} xp={experience.Current.Value:0}/{experience.Required.Value:0}"
                : "n/a";

            return
                $"hp={health.Current.Value:0}/{health.Maximum.Value:0} dead={health.IsDead} " +
                $"invuln={health.IsInvulnerable} god={health.IsInvulnerabilityLatched} gold={gold} {xp}";
        }

        [Command("player-heal", "Heal the player. Omit amount (or pass < 0) to fully reset HP and clear death.")]
        private static string PlayerHeal(float amount = -1f)
        {
            if (!DebugConsolePlayerResolver.TryResolvePlayerHealth(out var health))
            {
                return "Player health not found.";
            }

            if (amount < 0f)
            {
                health.Reset();
                return $"Player fully healed to {health.Current.Value:0}/{health.Maximum.Value:0}.";
            }

            health.Heal(null, amount);
            return $"Healed {amount:0}. HP {health.Current.Value:0}/{health.Maximum.Value:0}.";
        }

        [Command("player-damage", "Damage the player by the given amount.")]
        private static string PlayerDamage(float amount)
        {
            if (!DebugConsolePlayerResolver.TryResolvePlayerHealth(out var health))
            {
                return "Player health not found.";
            }

            if (health.IsInvulnerable)
            {
                return "Player is invulnerable. Damage ignored.";
            }

            health.TakeDamage(null, amount, null);
            return $"Dealt {amount:0}. HP {health.Current.Value:0}/{health.Maximum.Value:0} dead={health.IsDead}.";
        }

        [Command("player-kill", "Kill the player via Killable when present, otherwise lethal damage.")]
        private static string PlayerKill()
        {
            if (!DebugConsolePlayerResolver.TryResolvePlayer(out var player))
            {
                return "Player not found.";
            }

            var killable = player.GetComponentInChildren<KillableBehaviour>();
            if (killable?.Killable != null)
            {
                killable.Killable.Kill();
                return "Player Killable.Kill() invoked.";
            }

            if (!DebugConsolePlayerResolver.TryResolvePlayerHealth(out var health))
            {
                return "Player health not found.";
            }

            if (health.IsInvulnerable)
            {
                health.IsInvulnerable = false;
            }

            health.TakeDamage(null, health.Current.Value + 1f, null);
            return $"Player damaged to death. dead={health.IsDead}.";
        }

        [Command("player-god", "Toggle or set player invulnerability. Pass 1/0 or omit to toggle.")]
        private static string PlayerGod(int enabled = -1)
        {
            if (!DebugConsolePlayerResolver.TryResolvePlayerHealth(out var health))
            {
                return "Player health not found.";
            }

            if (enabled < 0)
            {
                health.IsInvulnerable = !health.IsInvulnerabilityLatched;
            }
            else
            {
                health.IsInvulnerable = enabled != 0;
            }

            return $"God mode={(health.IsInvulnerabilityLatched ? "on" : "off")} invuln={health.IsInvulnerable}.";
        }
    }
}
#endif
