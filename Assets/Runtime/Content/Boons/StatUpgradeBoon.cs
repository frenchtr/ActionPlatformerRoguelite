using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.IncomingDamageReduction;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.RunEconomy;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Sustain;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.VitalRegen;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons
{
    [CreateAssetMenu(
        fileName = "StatUpgradeBoon",
        menuName = "Action Platformer/Boons/Stat Upgrade")]
    public sealed class StatUpgradeBoon : ScriptableObject, IBoon, IHealingSource, IManaRestoreSource, IOfferingPrerequisites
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
        private BoonKind kind = BoonKind.StatUpgrade;
        [SerializeField]
        private bool isUnique;
        [SerializeField]
        private BuildTag[] tags = System.Array.Empty<BuildTag>();
        [SerializeField]
        private OfferingPrerequisite[] prerequisites = System.Array.Empty<OfferingPrerequisite>();
        [SerializeField]
        private int maxStacks;
        [SerializeField]
        private BoonRarity rarity;
        [SerializeField]
        private BoonRankMode rankMode;
        [SerializeField]
        private float[] rankValues = System.Array.Empty<float>();
        [SerializeField]
        private string rankDescriptionFormat;
        [SerializeField]
        private WeaponOfferFilter weaponFilter;
        [SerializeField]
        private string requiresBoonId;
        [SerializeField]
        private VerbLock requiresVerb;
        [SerializeField]
        private string[] excludedIds = System.Array.Empty<string>();

        public string Id => this.name;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public string Description => this.description;

        public Sprite Icon => this.icon;

        public IReadOnlyList<EffectTemplate> Effects =>
            this.effects ?? System.Array.Empty<EffectTemplate>();

        public BoonKind Kind => this.kind == 0 ? BoonKind.StatUpgrade : this.kind;

        public int MaxStacks => this.maxStacks;

        public BoonRarity Rarity => this.rarity;

        public int RankCap => this.maxStacks > 0 ? this.maxStacks : (this.isUnique ? 1 : 0);

        public BoonRankMode RankMode => this.rankMode;

        public IReadOnlyList<float> RankValues => this.rankValues ?? System.Array.Empty<float>();

        public string DescribeRank(int rank)
        {
            return BoonRankText.Describe(
                this.Description,
                this.rankDescriptionFormat,
                this.rankMode,
                this.rankValues,
                rank);
        }

        public WeaponOfferFilter WeaponFilter => this.weaponFilter;

        public string RequiresBoonId => this.requiresBoonId;

        public VerbLock RequiresVerb => this.requiresVerb;

        public IReadOnlyList<BuildTag> Tags => this.tags ?? System.Array.Empty<BuildTag>();

        public OfferingPrerequisite[] Prerequisites =>
            this.prerequisites ?? System.Array.Empty<OfferingPrerequisite>();

        public bool CanApply(IRunHost host)
        {
            if (host == null || !HasAnyCapability(host))
            {
                return false;
            }

            return UniqueBoonRules.Allows(this.isUnique, this, host)
                && OfferingPrerequisiteRules.Allows(this.prerequisites, host)
                && BoonOfferRules.Allows(
                    host,
                    this,
                    this.maxStacks,
                    this.weaponFilter,
                    this.requiresBoonId,
                    this.requiresVerb,
                    this.excludedIds);
        }

        public void Apply(IRunHost host)
        {
            if (host == null || this.effects == null || this.effects.Length == 0)
            {
                return;
            }

            new EffectsGrants().Apply(this.effects, EffectHosts.ForRunHost(host), this);
            UniqueBoonRules.MarkTaken(this.isUnique, this, host);
            BoonOfferRules.Note(host, this, this.maxStacks);
        }

        private static bool HasAnyCapability(IRunHost host)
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
