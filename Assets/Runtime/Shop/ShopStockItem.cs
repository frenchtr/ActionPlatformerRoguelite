using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop
{
    public sealed class ShopStockItem
    {
        public ShopStockItem(IOffering offering, int price)
        {
            this.Offering = offering;
            this.Price = price;
        }

        public IOffering Offering { get; }

        public int Price { get; }

        public bool IsSold { get; private set; }

        public void MarkSold()
        {
            this.IsSold = true;
        }
    }
}
