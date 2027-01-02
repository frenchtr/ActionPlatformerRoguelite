using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Tooltips;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons.ActiveBoons
{
    public readonly struct BoonIconState
    {
        public BoonIconState(string id, Sprite icon, int stackCount)
            : this(id, icon, stackCount, false, BoonRarity.Common, 0, string.Empty, string.Empty)
        {
        }

        public BoonIconState(
            string id,
            Sprite icon,
            int stackCount,
            bool showRarity,
            BoonRarity rarity,
            int rankCap)
            : this(id, icon, stackCount, showRarity, rarity, rankCap, string.Empty, string.Empty)
        {
        }

        public BoonIconState(
            string id,
            Sprite icon,
            int stackCount,
            bool showRarity,
            BoonRarity rarity,
            int rankCap,
            string title,
            string description)
        {
            this.Id = id ?? string.Empty;
            this.Icon = icon;
            this.StackCount = stackCount;
            this.ShowRarity = showRarity;
            this.Rarity = rarity;
            this.RankCap = rankCap;
            this.Title = title ?? string.Empty;
            this.Description = description ?? string.Empty;
        }

        public string Id { get; }

        public Sprite Icon { get; }

        public int StackCount { get; }

        public bool ShowRarity { get; }

        public BoonRarity Rarity { get; }

        public int RankCap { get; }

        public string Title { get; }

        public string Description { get; }

        public TooltipContent ToTooltip()
        {
            return new TooltipContent(
                this.Icon,
                this.Title,
                this.ShowRarity,
                this.Rarity,
                this.StackCount,
                this.RankCap,
                this.Description);
        }
    }
}
