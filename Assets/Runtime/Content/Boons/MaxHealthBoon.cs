using System.Collections.Generic;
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
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons
{
    [CreateAssetMenu(
        fileName = "MaxHealthBoon",
        menuName = "Action Platformer/Boons/Max Health")]
    public sealed class MaxHealthBoon : ScriptableObject, IBoon, IHealingSource, IOfferingPrerequisites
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
        private OfferingEffectType effectType;
        [SerializeField]
        private float amount = 25f;
        [SerializeField]
        private bool isUnique;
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
        private BuildTag[] tags = System.Array.Empty<BuildTag>();
        [SerializeField]
        private OfferingPrerequisite[] prerequisites = System.Array.Empty<OfferingPrerequisite>();

        public string Id => this.name;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public string Description => this.description;

        public Sprite Icon => this.icon;

        public BoonKind Kind => BoonKind.MaxHealth;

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

        public IReadOnlyList<EffectTemplate> Effects =>
            this.effects ?? System.Array.Empty<EffectTemplate>();

        public float Amount => this.amount;

        public IReadOnlyList<BuildTag> Tags => this.tags ?? System.Array.Empty<BuildTag>();

        public OfferingPrerequisite[] Prerequisites =>
            this.prerequisites ?? System.Array.Empty<OfferingPrerequisite>();

        public bool CanApply(IRunHost host)
        {
            if (host == null || !host.TryGet<IHasHealth>(out _))
            {
                return false;
            }

            return UniqueBoonRules.Allows(this.isUnique, this, host)
                && OfferingPrerequisiteRules.Allows(this.prerequisites, host)
                && BoonOfferRules.Allows(host, this, this.maxStacks, WeaponOfferFilter.Any, null, VerbLock.None, null);
        }

        public void Apply(IRunHost host)
        {
            if (host == null)
            {
                return;
            }

            if (this.effects != null && this.effects.Length > 0)
            {
                new EffectsGrants().Apply(this.effects, EffectHosts.ForRunHost(host), this);
                UniqueBoonRules.MarkTaken(this.isUnique, this, host);
                BoonOfferRules.Note(host, this, this.maxStacks);
                return;
            }

            if (!host.TryGet<IHasHealth>(out var recipient) || recipient.Health == null)
            {
                return;
            }

            if (this.IncreaseMaximumHealth(recipient))
            {
                UniqueBoonRules.MarkTaken(this.isUnique, this, host);
                BoonOfferRules.Note(host, this, this.maxStacks);
            }
        }

        private bool IncreaseMaximumHealth(IHasHealth recipient)
        {
            if (recipient.Health is not global::TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health health)
            {
                return false;
            }

            health.Maximum.Base += this.amount;
            health.Heal(this, this.amount);
            return true;
        }
    }
}
