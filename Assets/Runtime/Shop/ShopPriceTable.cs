using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop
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

        public int GetPrice(OfferingChoice choice)
        {
            if (choice == null)
            {
                return Math.Max(0, this.defaultPrice);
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
    }
}
