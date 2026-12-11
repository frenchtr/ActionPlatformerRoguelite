using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop
{
    /// <summary>
    /// Run-scoped stock memory keyed by shop room id. Survives reopen and room unload;
    /// clear when a new run begins.
    /// </summary>
    public interface IShopStockLedger
    {
        IReadOnlyList<ShopStockItem> GetOrCreate(
            string shopId,
            Func<IReadOnlyList<ShopStockItem>> draw);

        void Clear();
    }
}
