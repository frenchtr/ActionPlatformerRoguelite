using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Tooltips
{
    /// <summary>
    /// Card copy a Tooltip can show for one Boon, Condition, or Ability.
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
            string description,
            string subtitle = null)
        {
            this.Icon = icon;
            this.Title = title ?? string.Empty;
            this.ShowRarity = showRarity;
            this.Rarity = rarity;
            this.Rank = rank < 1 ? 1 : rank;
            this.RankCap = rankCap;
            this.Description = description ?? string.Empty;
            this.Subtitle = subtitle ?? string.Empty;
        }

        public Sprite Icon { get; }

        public string Title { get; }

        public bool ShowRarity { get; }

        public BoonRarity Rarity { get; }

        public int Rank { get; }

        public int RankCap { get; }

        public string Description { get; }

        public string Subtitle { get; }

        public bool ShowSubtitle => this.ShowRarity || !string.IsNullOrEmpty(this.Subtitle);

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

        public static TooltipContent Simple(Sprite icon, string title, string description, string subtitle = null)
        {
            return new TooltipContent(
                icon,
                title,
                false,
                default,
                1,
                0,
                description,
                subtitle);
        }
    }
}
