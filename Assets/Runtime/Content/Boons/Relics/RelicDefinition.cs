using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics
{
    [CreateAssetMenu(
        fileName = "Relic",
        menuName = "Action Platformer/Relics/Relic")]
    public sealed class RelicDefinition : ScriptableObject, IRelic, IBoon, IHealingSource, IOfferingPrerequisites
    {
        [SerializeField]
        private string id;
        [SerializeField]
        private string displayName;
        [SerializeField]
        [TextArea]
        private string description;
        [SerializeField]
        [TextArea]
        private string flavorText;
        [SerializeField]
        private Sprite icon;
        [SerializeField]
        private EffectTemplate[] effects;
        [SerializeField]
        private bool requiresMetaUnlock;
        [SerializeField]
        private BuildTag[] tags = System.Array.Empty<BuildTag>();
        [SerializeField]
        private BuildTag[] leanToward = System.Array.Empty<BuildTag>();
        [SerializeField]
        private BuildTag[] drop = System.Array.Empty<BuildTag>();
        [SerializeField]
        private OfferingPrerequisite[] prerequisites = System.Array.Empty<OfferingPrerequisite>();
        [SerializeField]
        private BoonRuleId rule;
        [SerializeField]
        private float rulePrimary;
        [SerializeField]
        private float ruleSecondary;
        [SerializeField]
        private int maxStacks = 1;
        [SerializeField]
        private BoonRarity rarity = BoonRarity.Uncommon;
        [SerializeField]
        private BoonRankMode rankMode;
        [SerializeField]
        private float[] rankValues = System.Array.Empty<float>();
        [SerializeField]
        private string rankDescriptionFormat;
        [SerializeField]
        private CardValueBinding[] bindings = System.Array.Empty<CardValueBinding>();
        [SerializeField]
        private CardValueBinding[] rankBindings = System.Array.Empty<CardValueBinding>();
        [SerializeField]
        private WeaponOfferFilter weaponFilter;
        [SerializeField]
        private VerbLock requiresVerb;
        [SerializeField]
        private string[] excludedIds = System.Array.Empty<string>();

        public BoonRuleId Rule => this.rule;

        public float RulePrimary => this.rulePrimary;

        public float RuleSecondary => this.ruleSecondary;

        public string Id => string.IsNullOrEmpty(this.id) ? this.name : this.id;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public string Description => this.description;

        public string FlavorText => this.flavorText ?? string.Empty;

        public Sprite Icon => this.icon;

        public BoonKind Kind => BoonKind.Relic;

        public IReadOnlyList<EffectTemplate> Effects =>
            this.effects ?? System.Array.Empty<EffectTemplate>();

        public bool RequiresMetaUnlock => this.requiresMetaUnlock;

        public IReadOnlyList<BuildTag> Tags => this.tags ?? System.Array.Empty<BuildTag>();

        public OfferingPrerequisite[] Prerequisites =>
            this.prerequisites ?? System.Array.Empty<OfferingPrerequisite>();

        public IReadOnlyList<BuildTag> LeanToward => this.leanToward ?? System.Array.Empty<BuildTag>();

        public IReadOnlyList<BuildTag> Drop => this.drop ?? System.Array.Empty<BuildTag>();

        public BoonRarity Rarity => this.rarity;

        /// <summary>
        /// A missing cap stays a single take. Authored caps, including Aegis's four ranks, win.
        /// </summary>
        public int RankCap => this.maxStacks <= 0 ? 1 : this.maxStacks;

        public BoonRankMode RankMode => this.rankMode;

        public IReadOnlyList<float> RankValues => this.rankValues ?? System.Array.Empty<float>();

        public string RankDescriptionFormat => this.rankDescriptionFormat ?? string.Empty;

        public IReadOnlyList<CardValueBinding> Bindings =>
            this.bindings ?? System.Array.Empty<CardValueBinding>();

        public IReadOnlyList<CardValueBinding> RankBindings =>
            this.rankBindings ?? System.Array.Empty<CardValueBinding>();

        public string DescribeRank(int rank)
        {
            return BoonRankText.Describe(
                this.Description,
                this.rankDescriptionFormat,
                this.rankMode,
                this.rankValues,
                rank);
        }

        public bool CanApply(IRunHost host)
        {
            if (host == null || !host.TryGet<IRelicInventory>(out _))
            {
                return false;
            }

            return this.TakenRank(host) < this.RankCap
                && OfferingPrerequisiteRules.Allows(this.prerequisites, host)
                && BoonOfferRules.Allows(
                    host,
                    this,
                    0,
                    this.weaponFilter,
                    null,
                    this.requiresVerb,
                    this.excludedIds);
        }

        public void Apply(IRunHost host)
        {
            if (host == null || !host.TryGet<IRelicInventory>(out var inventory))
            {
                return;
            }

            if (!this.CanApply(host))
            {
                return;
            }

            var next = this.TakenRank(host) + 1;
            if (!inventory.Owns(this) && !inventory.TryAdd(this))
            {
                return;
            }

            this.ApplyRank(host, next);
            BoonOfferRules.Note(host, this, this.RankCap);
        }

        public void OnAcquired(IRunHost host)
        {
            this.ApplyRank(host, 1);
        }

        private int TakenRank(IRunHost host)
        {
            var rank = BoonOfferRules.StackCount(host, this);
            if (rank < 1
                && host.TryGet<IRelicInventory>(out var inventory)
                && inventory.Owns(this))
            {
                return 1;
            }

            return rank;
        }

        private void ApplyRank(IRunHost host, int rank)
        {
            if (host == null)
            {
                return;
            }

            float? magnitude = this.rankMode == BoonRankMode.Absolute
                ? BoonRankText.ValueAt(this.rankValues, rank, 0.5f)
                : null;
            ContentEffectContexts.Apply(this.effects, host, this, magnitude);
            if (this.rule != BoonRuleId.None && host.TryGet<IBoonRules>(out var rules))
            {
                rules.Grant(this.rule, this.rulePrimary, this.ruleSecondary);
            }

            this.ArmDraftDirection(host);
        }

        private void ArmDraftDirection(IRunHost host)
        {
            if (this.leanToward == null || this.leanToward.Length == 0)
            {
                return;
            }

            if (host.TryGet<IDraftSympathy>(out var sympathy))
            {
                sympathy.Arm(this.leanToward, this.drop);
            }
        }
    }
}
