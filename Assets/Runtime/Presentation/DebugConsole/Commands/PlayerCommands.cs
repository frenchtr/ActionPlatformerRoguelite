#if UNITY_EDITOR || DEBUG
using System.Text;
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Commands
{
    public static class PlayerCommands
    {
        [Command("player.status", "Print player HP, mana, god mode, gold, XP, ability, relics.")]
        [Command("status", "Alias for player.status.")]
        private static string Status()
        {
            if (!DebugConsolePlayerResolver.TryResolvePlayerHealth(out var health))
            {
                return "Player health not found.";
            }

            DebugConsolePlayerResolver.TryResolveGoldWallet(out var wallet);
            DebugConsolePlayerResolver.TryResolvePlayerExperience(out var experience);
            DebugConsolePlayerResolver.TryResolvePlayerMana(out var mana);
            DebugConsolePlayerResolver.TryResolveAbilityCaster(out var caster);
            DebugConsolePlayerResolver.TryResolveRelicInventory(out var relics);
            DebugConsolePlayerResolver.TryResolveEvolutionState(out var evolutions);

            var gold = wallet != null ? wallet.Balance.ToString() : "n/a";
            var xp = experience != null
                ? $"level={experience.Level} xp={experience.Current.Value:0}/{experience.Required.Value:0}"
                : "n/a";
            var manaText = mana != null
                ? $"mana={mana.Current.Value:0}/{mana.Maximum.Value:0}"
                : "mana=n/a";
            var ability = caster != null
                ? $"abilityCd={caster.AbilityCooldown?.Remaining:0.##}/{caster.CooldownDuration:0.##} evolved={caster.IsEvolved}"
                : "ability=n/a";
            var relicCount = relics != null ? relics.Relics.Count.ToString() : "n/a";
            var evoCount = evolutions != null ? evolutions.AcquiredIds.Count.ToString() : "n/a";

            return
                $"hp={health.Current.Value:0}/{health.Maximum.Value:0} dead={health.IsDead} " +
                $"invuln={health.IsInvulnerable} god={health.IsInvulnerabilityLatched} " +
                $"{manaText} gold={gold} {xp} {ability} relics={relicCount} evolutions={evoCount}";
        }

        [Command("player.heal", "Heal the player. Omit amount (or pass < 0) to fully reset HP and clear death.")]
        [Command("heal", "Alias for player.heal.")]
        private static string Heal(float amount = -1f)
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

        [Command("player.damage", "Damage the player by the given amount.")]
        [Command("damage", "Alias for player.damage.")]
        private static string Damage(float amount)
        {
            if (!DebugConsolePlayerResolver.TryResolvePlayerHealth(out var health))
            {
                return "Player health not found.";
            }

            if (health.IsInvulnerable)
            {
                return "Player is invulnerable. Damage ignored.";
            }

            health.TakeDamage(null, amount, DamageTypes.Physical);
            return $"Dealt {amount:0}. HP {health.Current.Value:0}/{health.Maximum.Value:0} dead={health.IsDead}.";
        }

        [Command("player.kill", "Kill the player via Killable when present, otherwise lethal damage.")]
        [Command("kill", "Alias for player.kill.")]
        private static string Kill()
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

            health.TakeDamage(null, health.Current.Value + 1f, DamageTypes.Physical);
            return $"Player damaged to death. dead={health.IsDead}.";
        }

        [Command("player.god", "Toggle or set player God Mode: freeze health and mana. Pass 1/0 or omit to toggle.")]
        [Command("god", "Alias for player.god.")]
        private static string God(int enabled = -1)
        {
            if (!DebugConsolePlayerResolver.TryResolvePlayerHealth(out var health))
            {
                return "Player health not found.";
            }

            var next = enabled < 0 ? !health.IsInvulnerabilityLatched : enabled != 0;
            health.IsInvulnerable = next;
            var manaFrozen = false;
            if (DebugConsolePlayerResolver.TryResolvePlayerMana(out var mana))
            {
                mana.IsFrozen = next;
                manaFrozen = mana.IsFrozen;
            }

            return
                $"God mode={(health.IsInvulnerabilityLatched ? "on" : "off")} " +
                $"invuln={health.IsInvulnerable} manaFrozen={manaFrozen}.";
        }

        [Command("player.gold.add", "Add gold to the in-run wallet.")]
        [Command("gold.add", "Alias for player.gold.add.")]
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

        [Command("player.gold.set", "Set the in-run gold balance exactly.")]
        [Command("gold.set", "Alias for player.gold.set.")]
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

        [Command("player.xp.add", "Grant experience to the player.")]
        [Command("xp.add", "Alias for player.xp.add.")]
        private static string XpAdd(float amount)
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

        [Command("player.mana.status", "Print player mana.")]
        [Command("mana.status", "Alias for player.mana.status.")]
        [Command("mana", "Alias for player.mana.status.")]
        private static string ManaStatus()
        {
            if (!DebugConsolePlayerResolver.TryResolvePlayerMana(out var mana))
            {
                return "Player mana not found.";
            }

            return $"mana={mana.Current.Value:0}/{mana.Maximum.Value:0}.";
        }

        [Command("player.mana.set", "Set player mana exactly.")]
        [Command("mana.set", "Alias for player.mana.set.")]
        private static string ManaSet(float amount)
        {
            if (!DebugConsolePlayerResolver.TryResolvePlayerMana(out var mana))
            {
                return "Player mana not found.";
            }

            if (amount < 0f)
            {
                return $"Amount must be >= 0. Current={mana.Current.Value:0}.";
            }

            mana.Reset();
            var target = UnityEngine.Mathf.Min(amount, mana.Maximum.Value);
            var spend = mana.Current.Value - target;
            if (spend > 0f)
            {
                mana.Spend(null, spend);
            }

            return $"Mana set to {mana.Current.Value:0}/{mana.Maximum.Value:0}.";
        }

        [Command("player.mana.add", "Restore player mana.")]
        [Command("mana.add", "Alias for player.mana.add.")]
        private static string ManaAdd(float amount)
        {
            if (!DebugConsolePlayerResolver.TryResolvePlayerMana(out var mana))
            {
                return "Player mana not found.";
            }

            if (amount <= 0f)
            {
                return $"Amount must be > 0. Current={mana.Current.Value:0}.";
            }

            mana.Restore(null, amount);
            return $"Restored {amount:0} mana. {mana.Current.Value:0}/{mana.Maximum.Value:0}.";
        }

        [Command("player.mana.reset", "Reset player mana to maximum.")]
        [Command("mana.reset", "Alias for player.mana.reset.")]
        private static string ManaReset()
        {
            if (!DebugConsolePlayerResolver.TryResolvePlayerMana(out var mana))
            {
                return "Player mana not found.";
            }

            mana.Reset();
            return $"Mana reset to {mana.Current.Value:0}/{mana.Maximum.Value:0}.";
        }

        [Command("player.ability.status", "Print ability cooldown and evolved state.")]
        [Command("ability.status", "Alias for player.ability.status.")]
        [Command("ability", "Alias for player.ability.status.")]
        private static string AbilityStatus()
        {
            if (!DebugConsolePlayerResolver.TryResolveAbilityCaster(out var caster))
            {
                return "Ability caster not found.";
            }

            var cd = caster.AbilityCooldown;
            return
                $"ability ready={cd?.IsReady} remaining={cd?.Remaining:0.##} " +
                $"duration={caster.CooldownDuration:0.##} evolved={caster.IsEvolved}.";
        }

        [Command("player.ability.cast", "Force-cast the equipped ability.")]
        private static string AbilityCast()
        {
            if (!DebugConsolePlayerResolver.TryResolveAbilityCaster(out var caster))
            {
                return "Ability caster not found.";
            }

            return caster.TryCast()
                ? "Ability TryCast succeeded."
                : "Ability TryCast failed (cooldown/cost/conditions).";
        }

        [Command("player.ability.evolve", "Evolve the equipped ability loadout.")]
        private static string AbilityEvolve(float cooldownReduction = 0.5f)
        {
            if (!DebugConsolePlayerResolver.TryResolveAbilityCaster(out var caster))
            {
                return "Ability caster not found.";
            }

            if (caster.IsEvolved)
            {
                return "Ability already evolved.";
            }

            caster.Evolve(0f);
            var next = UnityEngine.Mathf.Max(
                AbilityCasterModule.MinimumCooldownDuration,
                caster.CooldownDuration - UnityEngine.Mathf.Max(0f, cooldownReduction));
            caster.SetCooldownDuration(next);
            return $"Ability evolved. duration={caster.CooldownDuration:0.##}.";
        }

        [Command("player.ability.cooldown.reset", "Reset the equipped ability cooldown.")]
        [Command("ability.ready", "Alias for player.ability.cooldown.reset.")]
        private static string AbilityCooldownReset()
        {
            if (!DebugConsolePlayerResolver.TryResolveAbilityCaster(out var caster))
            {
                return "Ability caster not found.";
            }

            caster.ResetCooldown();
            return "Ability cooldown reset.";
        }

        [Command("player.relics.status", "List owned relics.")]
        [Command("relics", "Alias for player.relics.status.")]
        private static string RelicsStatus()
        {
            if (!DebugConsolePlayerResolver.TryResolveRelicInventory(out var inventory))
            {
                return "Relic inventory not found.";
            }

            if (inventory.Relics.Count == 0)
            {
                return "relics: (none)";
            }

            var sb = new StringBuilder("relics:");
            for (var i = 0; i < inventory.Relics.Count; i++)
            {
                sb.Append(' ').Append(inventory.Relics[i]?.Id ?? "(null)");
            }

            return sb.ToString();
        }

        [Command("player.relics.add", "Grant a relic by definition id.")]
        [Command("relic.add", "Alias for player.relics.add.")]
        private static string RelicsAdd(string id)
        {
            if (!DebugConsolePlayerResolver.TryFindRelicDefinition(id, out var relic))
            {
                return $"Relic definition '{id}' not found.";
            }

            if (!DebugConsolePlayerResolver.TryResolveRunHost(out var host))
            {
                return "Offering host not found.";
            }

            relic.Apply(host);
            return DebugConsolePlayerResolver.TryResolveRelicInventory(out var inventory)
                && inventory.Owns(relic)
                ? $"Granted relic '{relic.Id}'."
                : $"Failed to grant relic '{relic.Id}' (already owned?).";
        }

        [Command("player.relics.clear", "Clear owned relics (does not undo applied effects).")]
        private static string RelicsClear()
        {
            if (!DebugConsolePlayerResolver.TryResolveRelicInventory(out var inventory))
            {
                return "Relic inventory not found.";
            }

            inventory.Clear();
            return "Relic inventory cleared.";
        }

        [Command("player.evolutions.status", "List acquired evolution ids.")]
        [Command("evo", "Alias for player.evolutions.status.")]
        private static string EvolutionsStatus()
        {
            if (!DebugConsolePlayerResolver.TryResolveEvolutionState(out var state))
            {
                return "Evolution state not found.";
            }

            if (state.AcquiredIds.Count == 0)
            {
                return "evolutions: (none)";
            }

            var sb = new StringBuilder("evolutions:");
            foreach (var id in state.AcquiredIds)
            {
                sb.Append(' ').Append(id);
            }

            return sb.ToString();
        }

        [Command("player.evolutions.add", "Acquire an evolution id.")]
        [Command("evo.add", "Alias for player.evolutions.add.")]
        private static string EvolutionsAdd(string id)
        {
            if (!DebugConsolePlayerResolver.TryResolveEvolutionState(out var state))
            {
                return "Evolution state not found.";
            }

            return state.TryAcquire(id)
                ? $"Acquired evolution '{id}'."
                : $"Failed to acquire evolution '{id}' (empty or already owned).";
        }
    }
}
#endif
