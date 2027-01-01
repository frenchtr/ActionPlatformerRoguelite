using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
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
        private Sprite icon;
        [SerializeField]
        private string rankDescriptionFormat;
        [SerializeField]
        private string rankTextFormat = "Rank {0}";

        public BoonTemplate Template => this.template;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName)
                ? (this.template != null ? this.template.Id : this.name)
                : this.displayName;

        public string Description => this.description ?? string.Empty;

        public Sprite Icon => this.icon;

        public string RankDescriptionFormat => this.rankDescriptionFormat ?? string.Empty;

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
            var format = string.IsNullOrEmpty(this.rankTextFormat) ? "Rank {0}" : this.rankTextFormat;
            return string.Format(format, shown);
        }
    }
}
