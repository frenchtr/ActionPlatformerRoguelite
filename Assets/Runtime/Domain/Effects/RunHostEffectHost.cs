using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.IncomingDamageReduction;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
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
    /// Typed host over a run host. Each capability resolves from the host's own
    /// query.
    /// </summary>
    internal sealed class RunHostEffectHost : IEffectHost
    {
        private readonly IRunHost host;

        public RunHostEffectHost(IRunHost host)
        {
            this.host = host;
        }

        public IHasMoveSpeed MoveSpeedOwner => this.Get<IHasMoveSpeed>();

        public IHealth Health => this.Get<IHasHealth>()?.Health;

        public IMana Mana => this.Get<IHasMana>()?.Mana;

        public IWeaponLoadout WeaponLoadout => this.Get<IWeaponLoadout>();

        public IAbilityLoadout AbilityLoadout => this.Get<IAbilityLoadout>();

        public IPlayerStats PlayerStats => this.Get<IPlayerStats>();

        public IRunRewardScalars RewardScalars => this.Get<IRunRewardScalars>();

        public IVitalRegen VitalRegen => this.Get<IVitalRegen>();

        public IBoonRules BoonRules => this.Get<IBoonRules>();

        public IBlockTuning BlockTuning => this.Get<IBlockTuning>();

        public IParryTuning ParryTuning => this.Get<IParryTuning>();

        public IDashTuning DashTuning => this.Get<IDashTuning>();

        public IJumpTuning JumpTuning => this.Get<IJumpTuning>();

        public IBackstepTuning BackstepTuning => this.Get<IBackstepTuning>();

        public IBowScalars BowScalars => this.Get<IBowScalars>();

        public IDashContactDamage DashContactDamage => this.Get<IDashContactDamage>();

        public IIncomingDamageReduction IncomingDamageReduction =>
            this.Get<IIncomingDamageReduction>();

        public DefenseWindowGrace DefenseWindowGrace => this.Get<DefenseWindowGrace>();

        public IConditionBank ConditionBank => this.Get<IConditionBank>();

        public IConditionOnKillRelay ConditionOnKillRelay => this.Get<IConditionOnKillRelay>();

        public ISustainOnKillRelay SustainOnKillRelay => this.Get<ISustainOnKillRelay>();

        public ISustainOnWeaponHitRelay SustainOnWeaponHitRelay =>
            this.Get<ISustainOnWeaponHitRelay>();

        public IManaStrikeHitRelay ManaStrikeHitRelay =>
            this.Get<IManaStrikeHitRelay>();

        public IFixedDamageRelicRelay FixedDamageRelicRelay =>
            this.Get<IFixedDamageRelicRelay>();

        public Component HostComponent => this.host as Component;

        private T Get<T>() where T : class
        {
            return this.host.TryGet<T>(out var capability) ? capability : null;
        }
    }
}
