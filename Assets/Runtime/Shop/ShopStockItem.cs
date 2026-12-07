using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop
{
    public sealed class ShopStockItem
    {
        /// <summary>
        /// Restock after every purchase. A non-negative count is a finite charge.
        /// </summary>
        public const int UnlimitedRestocks = -1;

        public ShopStockItem(IOffering offering, int price, int restocks = 0)
        {
            this.Offering = offering;
            this.Price = price;
            this.RestocksRemaining = restocks < 0 ? UnlimitedRestocks : restocks;
        }

        public IOffering Offering { get; private set; }

        public int Price { get; private set; }

        public bool IsSold { get; private set; }

        /// <summary>
        /// Purchases this slot can still refill. <see cref="UnlimitedRestocks"/> does not run out.
        /// </summary>
        public int RestocksRemaining { get; private set; }

        public bool CanRestock => this.RestocksRemaining != 0;

        public void MarkSold()
        {
            this.IsSold = true;
        }

        /// <summary>
        /// Replaces a sold slot with a new offering. A finite charge is spent. Unlimited restocks are not.
        /// </summary>
        public bool TryRestock(IOffering offering, int price)
        {
            if (!this.IsSold || !this.CanRestock || offering == null)
            {
                return false;
            }

            this.Offering = offering;
            this.Price = price;
            this.IsSold = false;
            if (this.RestocksRemaining > 0)
            {
                this.RestocksRemaining--;
            }

            return true;
        }
    }
}
