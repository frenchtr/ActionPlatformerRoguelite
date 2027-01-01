using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.IncomingDamageReduction;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.RunEconomy;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Sustain;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.VitalRegen;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Typed host over a health value. Used by Home Upgrade grants that apply
    /// directly to the run's health.
    /// </summary>
    internal sealed class HealthEffectHost : IEffectHost
    {
        private readonly IHealth health;

        public HealthEffectHost(IHealth health)
        {
            this.health = health;
        }

        public IHasMoveSpeed MoveSpeedOwner => null;

        public IHealth Health => this.health;

        public IMana Mana => null;

        public IWeaponLoadout WeaponLoadout => null;

        public IAbilityLoadout AbilityLoadout => null;

        public IPlayerStats PlayerStats => null;

        public IRunRewardScalars RewardScalars => null;

        public IVitalRegen VitalRegen => null;

        public IBoonRules BoonRules => null;

        public IBlockTuning BlockTuning => null;

        public IParryTuning ParryTuning => null;

        public IDashTuning DashTuning => null;

        public IJumpTuning JumpTuning => null;

        public IBackstepTuning BackstepTuning => null;

        public IBowScalars BowScalars => null;

        public IDashContactDamage DashContactDamage => null;

        public IIncomingDamageReduction IncomingDamageReduction => null;

        public DefenseWindowGrace DefenseWindowGrace => null;

        public IConditionBank ConditionBank => null;

        public IConditionOnKillRelay ConditionOnKillRelay => null;

        public ISustainOnKillRelay SustainOnKillRelay => null;

        public ISustainOnWeaponHitRelay SustainOnWeaponHitRelay => null;

        public IManaStrikeHitRelay ManaStrikeHitRelay => null;

        public IFixedDamageRelicRelay FixedDamageRelicRelay => null;

        public Component HostComponent => this.health as Component;
    }
}
