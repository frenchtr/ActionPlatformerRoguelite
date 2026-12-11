using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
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

        public IReadOnlyList<ShopStockItem> Draw(IRunHost host, System.Random random = null)
        {
            if (this.sourcePool == null || this.priceTable == null)
            {
                return Array.Empty<ShopStockItem>();
            }

            var choices = this.sourcePool.Draw(this.stockCount, host, random);
            if (choices == null || choices.Count == 0)
            {
                return Array.Empty<ShopStockItem>();
            }

            var restocks = this.RestocksPerSlot;
            var stock = new ShopStockItem[choices.Count];
            for (var i = 0; i < choices.Count; i++)
            {
                var choice = choices[i];
                stock[i] = new ShopStockItem(choice, this.priceTable.GetPrice(choice), restocks);
            }

            return stock;
        }

        /// <summary>
        /// Fills a sold slot with an offering that is not already on the shelf when the pool has one.
        /// A failed draw leaves the charge unspent so a later open can try again.
        /// </summary>
        public bool TryRestockSlot(
            ShopStockItem item,
            IRunHost host,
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

            var choice = this.PickReplacement(host, random, shelf);
            if (choice == null)
            {
                return false;
            }

            return item.TryRestock(choice, this.priceTable.GetPrice(choice));
        }

        private OfferingChoice PickReplacement(
            IRunHost host,
            System.Random random,
            IReadOnlyList<ShopStockItem> shelf)
        {
            var drawn = this.sourcePool.Draw(ReplacementCandidateLimit, host, random);
            if (drawn == null || drawn.Count == 0)
            {
                return null;
            }

            OfferingChoice fallback = null;
            for (var i = 0; i < drawn.Count; i++)
            {
                var choice = drawn[i];
                if (choice == null)
                {
                    continue;
                }

                fallback ??= choice;
                if (!ShelfContains(shelf, choice))
                {
                    return choice;
                }
            }

            return fallback;
        }

        private static bool ShelfContains(IReadOnlyList<ShopStockItem> shelf, OfferingChoice choice)
        {
            if (shelf == null || choice == null)
            {
                return false;
            }

            for (var i = 0; i < shelf.Count; i++)
            {
                if (ReferenceEquals(shelf[i]?.Choice?.Asset, choice.Asset))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
