using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Tooltips
{
    /// <summary>
    /// Offering-card fields a Tooltip can show for one Boon.
    /// </summary>
    public readonly struct TooltipContent
    {
        public TooltipContent(
            Sprite icon,
            string title,
            bool showRarity,
            BoonRarity rarity,
            int rank,
            int rankCap,
            string description)
        {
            this.Icon = icon;
            this.Title = title ?? string.Empty;
            this.ShowRarity = showRarity;
            this.Rarity = rarity;
            this.Rank = rank < 1 ? 1 : rank;
            this.RankCap = rankCap;
            this.Description = description ?? string.Empty;
        }

        public Sprite Icon { get; }

        public string Title { get; }

        public bool ShowRarity { get; }

        public BoonRarity Rarity { get; }

        public int Rank { get; }

        public int RankCap { get; }

        public string Description { get; }

        public bool IsEmpty =>
            this.Icon == null
            && string.IsNullOrEmpty(this.Title)
            && string.IsNullOrEmpty(this.Description);

        public static TooltipContent FromBoon(IBoon boon, int rank)
        {
            if (boon == null)
            {
                return default;
            }

            var shown = rank < 1 ? 1 : rank;
            return new TooltipContent(
                boon.Icon,
                boon.DisplayName,
                true,
                boon.Rarity,
                shown,
                boon.RankCap,
                boon.DescribeRank(shown));
        }
    }
}
