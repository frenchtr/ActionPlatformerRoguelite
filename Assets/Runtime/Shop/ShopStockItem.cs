using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop
{
    public sealed class ShopStockItem
    {
        public ShopStockItem(IOffering offering, int price, int restocks = 0)
        {
            this.Offering = offering;
            this.Price = price;
            this.RestocksRemaining = restocks < 0 ? 0 : restocks;
        }

        public IOffering Offering { get; private set; }

        public int Price { get; private set; }

        public bool IsSold { get; private set; }

        /// <summary>
        /// How many times this slot can be filled again after a purchase.
        /// </summary>
        public int RestocksRemaining { get; private set; }

        public void MarkSold()
        {
            this.IsSold = true;
        }

        /// <summary>
        /// Replaces a sold slot with a new offering and spends one restock charge.
        /// </summary>
        public bool TryRestock(IOffering offering, int price)
        {
            if (!this.IsSold || this.RestocksRemaining <= 0 || offering == null)
            {
                return false;
            }

            this.Offering = offering;
            this.Price = price;
            this.IsSold = false;
            this.RestocksRemaining--;
            return true;
        }
    }
}
