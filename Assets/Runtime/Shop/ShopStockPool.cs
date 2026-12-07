using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop
{
    /// <summary>
    /// Draws a small priced stock from an existing offering pool.
    /// A bought slot restocks. <see cref="RestocksPerSlot"/> of <see cref="ShopStockItem.UnlimitedRestocks"/> never runs out.
    /// </summary>
    [CreateAssetMenu(
        fileName = "Shop Stock Pool",
        menuName = "Action Platformer/Shop/Shop Stock Pool")]
    public sealed class ShopStockPool : ScriptableObject
    {
        public const int DefaultStockCount = 4;
        public const int DefaultRestocksPerSlot = ShopStockItem.UnlimitedRestocks;

        private const int ReplacementCandidateLimit = 64;

        [SerializeField]
        private CompositeOfferingPool sourcePool;

        [SerializeField]
        private ShopPriceTable priceTable;

        [SerializeField]
        [Range(1, 6)]
        private int stockCount = DefaultStockCount;

        [SerializeField]
        [Tooltip("Purchases a slot can refill. -1 restocks every purchase.")]
        private int restocksPerSlot = DefaultRestocksPerSlot;

        public int StockCount => this.stockCount;

        public int RestocksPerSlot =>
            this.restocksPerSlot < 0 ? ShopStockItem.UnlimitedRestocks : this.restocksPerSlot;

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

            var restocks = this.RestocksPerSlot;
            var stock = new ShopStockItem[offerings.Count];
            for (var i = 0; i < offerings.Count; i++)
            {
                var offering = offerings[i];
                stock[i] = new ShopStockItem(offering, this.priceTable.GetPrice(offering), restocks);
            }

            return stock;
        }

        /// <summary>
        /// Fills a sold slot with an offering that is not already on the shelf when the pool has one.
        /// A failed draw leaves the charge unspent so a later open can try again.
        /// </summary>
        public bool TryRestockSlot(
            ShopStockItem item,
            IOfferingHost host,
            System.Random random,
            IReadOnlyList<ShopStockItem> shelf)
        {
            if (item == null || host == null || !item.IsSold || !item.CanRestock)
            {
                return false;
            }

            if (this.sourcePool == null || this.priceTable == null)
            {
                return false;
            }

            var offering = this.PickReplacement(host, random, shelf);
            if (offering == null)
            {
                return false;
            }

            return item.TryRestock(offering, this.priceTable.GetPrice(offering));
        }

        private IOffering PickReplacement(
            IOfferingHost host,
            System.Random random,
            IReadOnlyList<ShopStockItem> shelf)
        {
            var drawn = this.sourcePool.Draw(ReplacementCandidateLimit, host, random);
            if (drawn == null || drawn.Count == 0)
            {
                return null;
            }

            IOffering fallback = null;
            for (var i = 0; i < drawn.Count; i++)
            {
                var offering = drawn[i];
                if (offering == null)
                {
                    continue;
                }

                fallback ??= offering;
                if (!ShelfContains(shelf, offering))
                {
                    return offering;
                }
            }

            return fallback;
        }

        private static bool ShelfContains(IReadOnlyList<ShopStockItem> shelf, IOffering offering)
        {
            if (shelf == null)
            {
                return false;
            }

            for (var i = 0; i < shelf.Count; i++)
            {
                if (ReferenceEquals(shelf[i]?.Offering, offering))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
