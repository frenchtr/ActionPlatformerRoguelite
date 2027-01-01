using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shops;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Shops
{
    /// <summary>
    /// Shops owner. Opens a visit, purchases, leaves, and clears stock.
    /// A purchase spends Gold through Runs and grants through Rewards.
    /// One Application implementation owns the visit; the Shop screen is a passive view.
    /// </summary>
    public interface IShops
    {
        event Action StateChanged;

        bool IsOpen { get; }

        string OpenShopId { get; }

        int StockCount { get; }

        int GoldOnHand { get; }

        IReadOnlyList<ShopStockItem> Stock { get; }

        int GetPrice(int index);

        bool TryGetStock(int index, out int price, out bool sold);

        bool OpenShop(string shopId = null);

        bool TryPurchase(int index);

        void Leave();

        void ClearStock();

        void BindWindow(IShopWindow window);

        void UnbindWindow(IShopWindow window);
    }
}
