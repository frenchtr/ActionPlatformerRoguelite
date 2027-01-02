using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// Boons owner for the run build. Clears relics, taken offerings, evolutions,
    /// conditions, and offering-mutated loadouts. Does not query IRunHost.
    /// </summary>
    public static class BoonBuild
    {
        /// <summary>
        /// Clears run-scoped offering build state. Order: inventories
        /// (relics and taken unique offerings), conditions (so a persistent rule unregisters
        /// without counting as a dispel), dash contact, on-kill registrations, then loadouts.
        /// The ability loadout also restores a mana cost that Hemomancer toggled off.
        /// </summary>
        public static void Clear(BoonBuildParts parts)
        {
            if (parts == null)
            {
                return;
            }

            parts.Sympathy?.Disarm();
            parts.Relics?.Clear();
            parts.Rules?.Clear();
            parts.Stacks?.Clear();
            parts.Instances?.Clear();
            parts.TakenBoons?.Clear();
            parts.TakenHeals?.Clear();
            parts.Conditions?.Clear();
            parts.DashContact?.Disable();
            parts.ConditionOnKill?.Clear();
            parts.SustainOnKill?.Clear();
            parts.SustainOnHit?.Clear();
            parts.ManaStrikeHit?.Clear();
            parts.FixedDamage?.Clear();
            parts.RewardScalars?.Reset();
            parts.VitalRegen?.ResetTuning();
            parts.DamageReduction?.ResetTuning();
            parts.Evolutions?.Clear();
            parts.Weapon?.Reset();

            if (parts.Ability != null)
            {
                parts.Ability.SetSpendsHealthInsteadOfMana(false);
                parts.Ability.Reset();
            }

            if (parts.MoveSpeed?.MoveSpeed is Stat moveStat)
            {
                moveStat.ClearModifiers();
            }

            parts.BlockTuning?.ResetTuning();
            parts.ParryTuning?.ResetTuning();
            parts.DashTuning?.ResetTuning();
            parts.JumpTuning?.ResetTuning();
            parts.BackstepTuning?.ResetTuning();
            parts.DefenseGrace?.ResetTuning();
        }

        public static void ResetForNewRun(BoonBuildParts parts)
        {
            Clear(parts);
        }
    }
}
