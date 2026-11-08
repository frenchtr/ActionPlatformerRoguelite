using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop
{
    /// <summary>
    /// Draws a small priced stock from an existing offering pool.
    /// </summary>
    [CreateAssetMenu(
        fileName = "Shop Stock Pool",
        menuName = "Action Platformer/Shop/Shop Stock Pool")]
    public sealed class ShopStockPool : ScriptableObject
    {
        public const int DefaultStockCount = 4;

        [SerializeField]
        private CompositeOfferingPool sourcePool;

        [SerializeField]
        private ShopPriceTable priceTable;

        [SerializeField]
        [Range(1, 6)]
        private int stockCount = DefaultStockCount;

        public int StockCount => this.stockCount;

        public IReadOnlyList<ShopStockItem> Draw(IOfferingHost host, System.Random random = null)
        {
            if (this.sourcePool == null || this.priceTable == null)
            {
                return Array.Empty<ShopStockItem>();
            }

            var offerings = this.sourcePool.Draw(this.stockCount, host, random);
            if (offerings == null || offerings.Count == 0)
            {
                return Array.Empty<ShopStockItem>();
            }

            var stock = new ShopStockItem[offerings.Count];
            for (var i = 0; i < offerings.Count; i++)
            {
                var offering = offerings[i];
                stock[i] = new ShopStockItem(offering, this.priceTable.GetPrice(offering));
            }

            return stock;
        }
    }
}
