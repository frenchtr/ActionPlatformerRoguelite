using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop
{
    /// <summary>
    /// One shop visit: priced stock, buy attempts, and leave without forcing a purchase.
    /// </summary>
    public sealed class ShopVisit
    {
        private readonly IGoldWallet wallet;
        private readonly IOfferingHost host;
        private readonly List<ShopStockItem> stock = new();

        public ShopVisit(IGoldWallet wallet, IOfferingHost host, IReadOnlyList<ShopStockItem> stockItems)
        {
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.host = host ?? throw new ArgumentNullException(nameof(host));
            if (stockItems == null)
            {
                throw new ArgumentNullException(nameof(stockItems));
            }

            for (var i = 0; i < stockItems.Count; i++)
            {
                if (stockItems[i] != null)
                {
                    this.stock.Add(stockItems[i]);
                }
            }
        }

        public IReadOnlyList<ShopStockItem> Stock => this.stock;

        public int GoldBalance => this.wallet.Balance;

        public bool TryBuy(int index)
        {
            if (index < 0 || index >= this.stock.Count)
            {
                return false;
            }

            var item = this.stock[index];
            if (item == null || item.IsSold || item.Offering == null)
            {
                return false;
            }

            if (!item.Offering.CanOffer(this.host))
            {
                return false;
            }

            if (!this.wallet.TrySpend(item.Price))
            {
                return false;
            }

            item.Offering.Apply(this.host);
            item.MarkSold();
            return true;
        }
    }
}
