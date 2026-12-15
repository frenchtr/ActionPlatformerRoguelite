using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering
{
    public readonly struct OfferingPresentation
    {
        public string Title { get; init; }
        public string Description { get; init; }
        public Sprite Icon { get; init; }
        public bool ShowRarity { get; init; }
        public BoonRarity Rarity { get; init; }
        public int Rank { get; init; }
        public int RankCap { get; init; }
    }
}
