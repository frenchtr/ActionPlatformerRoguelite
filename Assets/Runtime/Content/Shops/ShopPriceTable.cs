using System;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Shops
{
    /// <summary>
    /// Simple kind → price lookup for shop stock. Expand later in APR-26.
    /// </summary>
    [CreateAssetMenu(
        fileName = "Shop Price Table",
        menuName = "Action Platformer/Shop/Shop Price Table")]
    public sealed class ShopPriceTable : ScriptableObject
    {
        [SerializeField]
        private int defaultPrice = 30;

        [SerializeField]
        private KindPrice[] kindPrices = Array.Empty<KindPrice>();

        [SerializeField]
        private RarityPrice[] rarityPrices = Array.Empty<RarityPrice>();

        public int GetPrice(OfferingChoice choice)
        {
            return this.GetPrice(choice, 1);
        }

        public int GetPrice(OfferingChoice choice, int offerRank)
        {
            if (choice == null)
            {
                return Math.Max(0, this.defaultPrice);
            }

            if (choice.Boon != null)
            {
                var listed = this.FindRarityPrice(choice.Boon.Rarity);
                if (listed >= 0)
                {
                    var rank = offerRank < 1 ? 1 : offerRank;
                    return Math.Max(0, listed * rank);
                }
            }

            var kind = choice.IsHeal ? 0 : choice.Boon != null ? (int)choice.Boon.Kind : -1;
            for (var i = 0; i < this.kindPrices.Length; i++)
            {
                if (this.kindPrices[i].Kind == kind)
                {
                    return Math.Max(0, this.kindPrices[i].Price);
                }
            }

            return Math.Max(0, this.defaultPrice);
        }

        private int FindRarityPrice(BoonRarity rarity)
        {
            for (var i = 0; i < this.rarityPrices.Length; i++)
            {
                if (this.rarityPrices[i].Rarity == (int)rarity)
                {
                    return this.rarityPrices[i].Price;
                }
            }

            return -1;
        }

        [Serializable]
        private struct KindPrice
        {
            [SerializeField]
            private int kind;

            [SerializeField]
            private int price;

            public int Kind => this.kind;

            public int Price => this.price;
        }

        [Serializable]
        private struct RarityPrice
        {
            [SerializeField]
            private int rarity;

            [SerializeField]
            private int price;

            public int Rarity => this.rarity;

            public int Price => this.price;
        }
    }
}
