using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons
{
    /// <summary>
    /// Authored boon card. Rules and effects live here. Icon and display text live on the presentation asset.
    /// </summary>
    [CreateAssetMenu(
        fileName = "BoonTemplate",
        menuName = "Action Platformer/Boons/Boon Template")]
    public sealed class BoonTemplate : ScriptableObject, IBoonTemplate, IBoon, IHealingSource, IManaRestoreSource, IOfferingPrerequisites
    {
        [SerializeField]
        private EffectTemplate[] effects;
        [SerializeField]
        private BoonKind kind = BoonKind.StatUpgrade;
        [SerializeField]
        private bool changesFightRule;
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
        private WeaponOfferFilter weaponFilter;
        [SerializeField]
        private ScriptableObject requiresBoon;
        [SerializeField]
        private VerbLock requiresVerb;
        [SerializeField]
        private string[] excludedIds = System.Array.Empty<string>();

        public string Id => this.name;

        public IReadOnlyList<EffectTemplate> Effects =>
            this.effects ?? System.Array.Empty<EffectTemplate>();

        public BoonKind Kind => this.kind == 0 ? BoonKind.StatUpgrade : this.kind;

        public bool ChangesFightRule => this.changesFightRule;

        public bool IsUnique => this.isUnique;

        public int MaxStacks => this.maxStacks;

        public BoonRarity Rarity => this.rarity;

        public int RankCap => this.maxStacks > 0 ? this.maxStacks : (this.isUnique ? 1 : 0);

        public BoonRankMode RankMode => this.rankMode;

        public IReadOnlyList<float> RankValues => this.rankValues ?? System.Array.Empty<float>();

        public WeaponOfferFilter WeaponFilter => this.weaponFilter;

        public IBoon RequiresBoon => this.requiresBoon as IBoon;

        public VerbLock RequiresVerb => this.requiresVerb;

        public IReadOnlyList<string> ExcludedIds => this.excludedIds ?? System.Array.Empty<string>();

        public IReadOnlyList<BuildTag> Tags => this.tags ?? System.Array.Empty<BuildTag>();

        public OfferingPrerequisite[] Prerequisites =>
            this.prerequisites ?? System.Array.Empty<OfferingPrerequisite>();

        /// <summary>
        /// Offering pipeline adapter. Authored display text lives on the presentation asset.
        /// </summary>
        public string DisplayName => this.Id;

        public string Description => string.Empty;

        public Sprite Icon => null;

        public string DescribeRank(int rank)
        {
            _ = rank;
            return string.Empty;
        }

        public bool CanApply(IRunHost host)
        {
            return BoonTemplateRules.CanApply(this, host);
        }

        public void Apply(IRunHost host)
        {
            if (!this.CanApply(host))
            {
                return;
            }

            if (this.effects == null || this.effects.Length == 0)
            {
                return;
            }

            ContentEffectContexts.Apply(this.effects, host, this);
            BoonTemplateRules.NoteGranted(this, host);
        }
    }
}
