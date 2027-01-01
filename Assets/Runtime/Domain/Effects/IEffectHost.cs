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
    /// Typed host an effect list applies to. The Effects module resolves every
    /// capability and stat target from this surface.
    /// </summary>
    public interface IEffectHost
    {
        IHasMoveSpeed MoveSpeedOwner { get; }

        IHealth Health { get; }

        IMana Mana { get; }

        IWeaponLoadout WeaponLoadout { get; }

        IAbilityLoadout AbilityLoadout { get; }

        IPlayerStats PlayerStats { get; }

        IRunRewardScalars RewardScalars { get; }

        IVitalRegen VitalRegen { get; }

        IBoonRules BoonRules { get; }

        IBlockTuning BlockTuning { get; }

        IParryTuning ParryTuning { get; }

        IDashTuning DashTuning { get; }

        IJumpTuning JumpTuning { get; }

        IBackstepTuning BackstepTuning { get; }

        IBowScalars BowScalars { get; }

        IDashContactDamage DashContactDamage { get; }

        IIncomingDamageReduction IncomingDamageReduction { get; }

        DefenseWindowGrace DefenseWindowGrace { get; }

        IConditionBank ConditionBank { get; }

        IConditionOnKillRelay ConditionOnKillRelay { get; }

        ISustainOnKillRelay SustainOnKillRelay { get; }

        ISustainOnWeaponHitRelay SustainOnWeaponHitRelay { get; }

        IManaStrikeHitRelay ManaStrikeHitRelay { get; }

        IFixedDamageRelicRelay FixedDamageRelicRelay { get; }

        Component HostComponent { get; }
    }
}
