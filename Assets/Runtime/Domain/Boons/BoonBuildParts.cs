using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.IncomingDamageReduction;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.RunEconomy;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Sustain;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.VitalRegen;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// Boons-owned build pieces. Clear reads these parts; it does not query IRunHost.
    /// </summary>
    public sealed class BoonBuildParts
    {
        public IDraftSympathy Sympathy { get; set; }

        public IRelicInventory Relics { get; set; }

        public IBoonRules Rules { get; set; }

        public IBoonStacks Stacks { get; set; }

        public IBoonInstances Instances { get; set; }

        public ITakenBoons TakenBoons { get; set; }

        public ITakenHeals TakenHeals { get; set; }

        public IConditionBank Conditions { get; set; }

        public IDashContactDamage DashContact { get; set; }

        public IConditionOnKillRelay ConditionOnKill { get; set; }

        public ISustainOnKillRelay SustainOnKill { get; set; }

        public ISustainOnWeaponHitRelay SustainOnHit { get; set; }

        public IManaStrikeHitRelay ManaStrikeHit { get; set; }

        public IFixedDamageRelicRelay FixedDamage { get; set; }

        public IRunRewardScalars RewardScalars { get; set; }

        public IVitalRegen VitalRegen { get; set; }

        public IIncomingDamageReduction DamageReduction { get; set; }

        public IEvolutionState Evolutions { get; set; }

        public IWeaponLoadout Weapon { get; set; }

        public IAbilityLoadout Ability { get; set; }

        public IHasMoveSpeed MoveSpeed { get; set; }

        public IBlockTuning BlockTuning { get; set; }

        public IParryTuning ParryTuning { get; set; }

        public IDashTuning DashTuning { get; set; }

        public IJumpTuning JumpTuning { get; set; }

        public IBackstepTuning BackstepTuning { get; set; }

        public DefenseWindowGrace DefenseGrace { get; set; }

        /// <summary>
        /// Collects build pieces from a host bag. Boons owns this mapping so callers
        /// do not clear the build through IRunHost.TryGet.
        /// </summary>
        public static BoonBuildParts FromHost(IRunHost host)
        {
            var parts = new BoonBuildParts();
            if (host == null)
            {
                return parts;
            }

            host.TryGet(out IDraftSympathy sympathy);
            host.TryGet(out IRelicInventory relics);
            host.TryGet(out IBoonRules rules);
            host.TryGet(out IBoonStacks stacks);
            host.TryGet(out IBoonInstances instances);
            host.TryGet(out ITakenBoons takenBoons);
            host.TryGet(out ITakenHeals takenHeals);
            host.TryGet(out IConditionBank conditions);
            host.TryGet(out IDashContactDamage dashContact);
            host.TryGet(out IConditionOnKillRelay conditionOnKill);
            host.TryGet(out ISustainOnKillRelay sustainOnKill);
            host.TryGet(out ISustainOnWeaponHitRelay sustainOnHit);
            host.TryGet(out IManaStrikeHitRelay manaStrikeHit);
            host.TryGet(out IFixedDamageRelicRelay fixedDamage);
            host.TryGet(out IRunRewardScalars rewardScalars);
            host.TryGet(out IVitalRegen vitalRegen);
            host.TryGet(out IIncomingDamageReduction damageReduction);
            host.TryGet(out IEvolutionState evolutions);
            host.TryGet(out IWeaponLoadout weapon);
            host.TryGet(out IAbilityLoadout ability);
            host.TryGet(out IHasMoveSpeed moveSpeed);
            host.TryGet(out IBlockTuning blockTuning);
            host.TryGet(out IParryTuning parryTuning);
            host.TryGet(out IDashTuning dashTuning);
            host.TryGet(out IJumpTuning jumpTuning);
            host.TryGet(out IBackstepTuning backstepTuning);
            host.TryGet(out DefenseWindowGrace defenseGrace);

            parts.Sympathy = sympathy;
            parts.Relics = relics;
            parts.Rules = rules;
            parts.Stacks = stacks;
            parts.Instances = instances;
            parts.TakenBoons = takenBoons;
            parts.TakenHeals = takenHeals;
            parts.Conditions = conditions;
            parts.DashContact = dashContact;
            parts.ConditionOnKill = conditionOnKill;
            parts.SustainOnKill = sustainOnKill;
            parts.SustainOnHit = sustainOnHit;
            parts.ManaStrikeHit = manaStrikeHit;
            parts.FixedDamage = fixedDamage;
            parts.RewardScalars = rewardScalars;
            parts.VitalRegen = vitalRegen;
            parts.DamageReduction = damageReduction;
            parts.Evolutions = evolutions;
            parts.Weapon = weapon;
            parts.Ability = ability;
            parts.MoveSpeed = moveSpeed;
            parts.BlockTuning = blockTuning;
            parts.ParryTuning = parryTuning;
            parts.DashTuning = dashTuning;
            parts.JumpTuning = jumpTuning;
            parts.BackstepTuning = backstepTuning;
            parts.DefenseGrace = defenseGrace;
            return parts;
        }

        /// <summary>
        /// Collects build pieces from the player body. Missing pieces stay null.
        /// </summary>
        public static BoonBuildParts FromPlayer(GameObject root)
        {
            var parts = new BoonBuildParts();
            if (root == null)
            {
                return parts;
            }

            parts.Sympathy = Find<IDraftSympathy>(root);
            parts.Relics = Find<IRelicInventory>(root);
            parts.Rules = Find<IBoonRules>(root);
            parts.Stacks = Find<IBoonStacks>(root);
            parts.Instances = Find<IBoonInstances>(root);
            parts.TakenBoons = Find<ITakenBoons>(root);
            parts.TakenHeals = Find<ITakenHeals>(root);
            parts.Conditions = Find<IConditionBank>(root);
            parts.DashContact = Find<IDashContactDamage>(root);
            parts.ConditionOnKill = Find<IConditionOnKillRelay>(root);
            parts.SustainOnKill = Find<ISustainOnKillRelay>(root);
            parts.SustainOnHit = Find<ISustainOnWeaponHitRelay>(root);
            parts.ManaStrikeHit = Find<IManaStrikeHitRelay>(root);
            parts.FixedDamage = Find<IFixedDamageRelicRelay>(root);
            parts.RewardScalars = Find<IRunRewardScalars>(root);
            parts.VitalRegen = Find<IVitalRegen>(root);
            parts.DamageReduction = Find<IIncomingDamageReduction>(root);
            parts.Evolutions = Find<IEvolutionState>(root);
            parts.Weapon = Find<IWeaponLoadout>(root);
            parts.Ability = Find<IAbilityLoadout>(root);
            parts.MoveSpeed = Find<IHasMoveSpeed>(root);
            parts.BlockTuning = Find<IBlockTuning>(root);
            parts.ParryTuning = Find<IParryTuning>(root);
            parts.DashTuning = Find<IDashTuning>(root);
            parts.JumpTuning = Find<IJumpTuning>(root);
            parts.BackstepTuning = Find<IBackstepTuning>(root);
            parts.DefenseGrace = Find<DefenseWindowGrace>(root);
            return parts;
        }

        private static T Find<T>(GameObject root) where T : class
        {
            return root.GetComponent<T>()
                ?? root.GetComponentInChildren<T>(true)
                ?? root.GetComponentInParent<T>();
        }
    }
}
