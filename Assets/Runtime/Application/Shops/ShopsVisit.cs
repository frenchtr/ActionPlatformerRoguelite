using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shops;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Shops
{
    /// <summary>
    /// Shops visit commands. Presentation supplies the open/purchase/leave work.
    /// </summary>
    public sealed class ShopsVisit : IShops
    {
        private readonly Func<string, bool> open;
        private readonly Func<int, bool> purchase;
        private readonly Action leave;
        private readonly Action clearStock;
        private readonly Func<bool> isOpen;
        private readonly Func<string> openShopId;

        public ShopsVisit(
            Func<string, bool> open,
            Func<int, bool> purchase,
            Action leave,
            Action clearStock,
            Func<bool> isOpen,
            Func<string> openShopId)
        {
            this.open = open ?? throw new ArgumentNullException(nameof(open));
            this.purchase = purchase ?? throw new ArgumentNullException(nameof(purchase));
            this.leave = leave ?? throw new ArgumentNullException(nameof(leave));
            this.clearStock = clearStock;
            this.isOpen = isOpen ?? throw new ArgumentNullException(nameof(isOpen));
            this.openShopId = openShopId ?? throw new ArgumentNullException(nameof(openShopId));
        }

        public bool IsOpen => this.isOpen();

        public string OpenShopId => this.openShopId();

        public bool OpenShop(string shopId = null)
        {
            return this.open(shopId);
        }

        public bool TryPurchase(int index)
        {
            return this.purchase(index);
        }

        public void Leave()
        {
            this.leave();
        }

        public void ClearStock()
        {
            this.clearStock?.Invoke();
        }
    }
}
