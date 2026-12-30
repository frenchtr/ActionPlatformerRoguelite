using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.RunEconomy;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Shop
{
    /// <summary>
    /// One shop visit: priced stock, buy attempts, and leave without forcing a purchase.
    /// </summary>
    public sealed class ShopVisit
    {
        private readonly IGoldWallet wallet;
        private readonly IRunHost host;
        private readonly Action<ShopStockItem> restockSlot;
        private readonly List<ShopStockItem> stock = new();

        public ShopVisit(
            IGoldWallet wallet,
            IRunHost host,
            IReadOnlyList<ShopStockItem> stockItems,
            Action<ShopStockItem> restockSlot = null)
        {
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.host = host ?? throw new ArgumentNullException(nameof(host));
            this.restockSlot = restockSlot;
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

        public int GetPrice(int index)
        {
            if (index < 0 || index >= this.stock.Count)
            {
                return 0;
            }

            var item = this.stock[index];
            if (item == null)
            {
                return 0;
            }

            return ShopPricing.Apply(item.Price, this.ResolveShopPriceMultiplier());
        }

        public bool TryBuy(int index)
        {
            if (index < 0 || index >= this.stock.Count)
            {
                return false;
            }

            var item = this.stock[index];
            if (item == null || item.IsSold || item.Choice == null)
            {
                return false;
            }

            if (!item.Choice.CanOffer(this.host))
            {
                return false;
            }

            var price = this.GetPrice(index);
            if (!this.wallet.TrySpend(price))
            {
                return false;
            }

            item.Choice.Apply(this.host);
            item.MarkSold();
            if (item.CanRestock)
            {
                this.restockSlot?.Invoke(item);
            }

            return true;
        }

        /// <summary>
        /// Fills sold slots that still have a restock charge. A purchase already tries once;
        /// call this on open when that draw came back empty.
        /// </summary>
        public void RestockSoldSlots()
        {
            if (this.restockSlot == null)
            {
                return;
            }

            for (var i = 0; i < this.stock.Count; i++)
            {
                var item = this.stock[i];
                if (item != null && item.IsSold && item.CanRestock)
                {
                    this.restockSlot(item);
                }
            }
        }

        private float ResolveShopPriceMultiplier()
        {
            if (this.host.TryGet<IRunRewardScalars>(out var scalars) && scalars.ShopPrice != null)
            {
                return scalars.ShopPrice.Value;
            }

            return 1f;
        }
    }
}
