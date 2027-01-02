using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons
{
    /// <summary>
    /// Authored card presentation for one boon template. Gameplay code does not read this asset.
    /// </summary>
    [CreateAssetMenu(
        fileName = "BoonPresentation",
        menuName = "Action Platformer/Boons/Boon Presentation")]
    public sealed class BoonPresentation : ScriptableObject
    {
        [SerializeField]
        private BoonTemplate template;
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
        private string rankDescriptionFormat;
        [SerializeField]
        private string rankTextFormat = "Rank {0}";
        [SerializeField]
        private CardValueBinding[] bindings = System.Array.Empty<CardValueBinding>();
        [SerializeField]
        private CardValueBinding[] rankBindings = System.Array.Empty<CardValueBinding>();

        public BoonTemplate Template => this.template;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName)
                ? (this.template != null ? this.template.Id : this.name)
                : this.displayName;

        public string Description => this.description ?? string.Empty;

        public string FlavorText => this.flavorText ?? string.Empty;

        public Sprite Icon => this.icon;

        public string RankDescriptionFormat => this.rankDescriptionFormat ?? string.Empty;

        public string RankTextFormat =>
            string.IsNullOrEmpty(this.rankTextFormat) ? "Rank {0}" : this.rankTextFormat;

        public IReadOnlyList<CardValueBinding> Bindings =>
            this.bindings ?? System.Array.Empty<CardValueBinding>();

        public IReadOnlyList<CardValueBinding> RankBindings =>
            this.rankBindings ?? System.Array.Empty<CardValueBinding>();

        public IReadOnlyList<EffectTemplate> Effects =>
            this.template != null ? this.template.Effects : System.Array.Empty<EffectTemplate>();

        public string DescribeRank(int rank)
        {
            var templateRankMode = this.template != null ? this.template.RankMode : BoonRankMode.Additive;
            float[] values = null;
            if (this.template != null)
            {
                var authored = this.template.RankValues;
                if (authored != null && authored.Count > 0)
                {
                    values = new float[authored.Count];
                    for (var i = 0; i < authored.Count; i++)
                    {
                        values[i] = authored[i];
                    }
                }
            }

            return BoonRankText.Describe(
                this.Description,
                this.RankDescriptionFormat,
                templateRankMode,
                values,
                rank);
        }

        public string RankText(int rank)
        {
            var shown = rank < 1 ? 1 : rank;
            if (this.RankBindings.Count > 0)
            {
                var context = new CardTextContext { Rank = shown };
                return CardTextResolver.ResolvePlain(this.RankTextFormat, this.RankBindings, context);
            }

            return string.Format(this.RankTextFormat, shown);
        }
    }
}
