using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops.ShopMenu
{
    public readonly struct ShopPresentation
    {
        public string Title { get; init; }

        public string Description { get; init; }

        public Sprite Icon { get; init; }

        public int Price { get; init; }

        public bool IsSold { get; init; }

        public bool CanAfford { get; init; }

        public string Tooltip { get; init; }
    }
}
