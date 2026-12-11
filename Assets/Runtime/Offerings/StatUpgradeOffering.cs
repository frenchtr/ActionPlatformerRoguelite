using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.IncomingDamageReduction;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.RunEconomy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Sustain;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.VitalRegen;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    [CreateAssetMenu(
        fileName = "StatUpgradeOffering",
        menuName = "Action Platformer/Offerings/Stat Upgrade")]
    public sealed class StatUpgradeOffering : ScriptableObject, IOffering, IHealingSource, IManaRestoreSource
    {
        [SerializeField]
        private string displayName;
        [SerializeField]
        [TextArea]
        private string description;
        [SerializeField]
        private Sprite icon;
        [SerializeField]
        private EffectTemplate[] effects;
        [SerializeField]
        private OfferingKind kind = OfferingKind.StatUpgrade;
        [SerializeField]
        private bool isUnique;
        [SerializeField]
        private BuildTag[] tags = System.Array.Empty<BuildTag>();
        [SerializeField]
        private OfferingPrerequisite[] prerequisites = System.Array.Empty<OfferingPrerequisite>();

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public string Description => this.description;

        public Sprite Icon => this.icon;

        public IReadOnlyList<EffectTemplate> Effects =>
            this.effects ?? System.Array.Empty<EffectTemplate>();

        public OfferingKind Kind => this.kind;

        public IReadOnlyList<BuildTag> Tags => this.tags ?? System.Array.Empty<BuildTag>();

        public bool CanOffer(IOfferingHost host)
        {
            if (host == null || !HasAnyCapability(host))
            {
                return false;
            }

            return UniqueOfferingRules.Allows(this.isUnique, this, host)
                && OfferingPrerequisiteRules.Allows(this.prerequisites, host);
        }

        public void Apply(IOfferingHost host)
        {
            if (host == null || this.effects == null || this.effects.Length == 0)
            {
                return;
            }

            EffectTemplate.InvokeAll(this.effects, new EffectSituation(host, this));
            UniqueOfferingRules.MarkTaken(this.isUnique, this, host);
        }

        private static bool HasAnyCapability(IOfferingHost host)
        {
            return host.TryGet<IHasMoveSpeed>(out _)
                || host.TryGet<IHasMana>(out _)
                || host.TryGet<IHasHealth>(out _)
                || host.TryGet<IWeaponLoadout>(out _)
                || host.TryGet<IAbilityLoadout>(out _)
                || host.TryGet<IBlockTuning>(out _)
                || host.TryGet<IParryTuning>(out _)
                || host.TryGet<IDashTuning>(out _)
                || host.TryGet<IJumpTuning>(out _)
                || host.TryGet<IDashContactDamage>(out _)
                || host.TryGet<IRunRewardScalars>(out _)
                || host.TryGet<ISustainOnKillRelay>(out _)
                || host.TryGet<ISustainOnWeaponHitRelay>(out _)
                || host.TryGet<IVitalRegen>(out _)
                || host.TryGet<IIncomingDamageReduction>(out _);
        }
    }
}
