using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.ActiveBoons
{
    public readonly struct BoonIconState
    {
        public BoonIconState(string id, Sprite icon, int stackCount)
            : this(id, icon, stackCount, false, BoonRarity.Common, 0)
        {
        }

        public BoonIconState(
            string id,
            Sprite icon,
            int stackCount,
            bool showRarity,
            BoonRarity rarity,
            int rankCap)
        {
            this.Id = id ?? string.Empty;
            this.Icon = icon;
            this.StackCount = stackCount;
            this.ShowRarity = showRarity;
            this.Rarity = rarity;
            this.RankCap = rankCap;
        }

        public string Id { get; }

        public Sprite Icon { get; }

        public int StackCount { get; }

        public bool ShowRarity { get; }

        public BoonRarity Rarity { get; }

        public int RankCap { get; }
    }
}
