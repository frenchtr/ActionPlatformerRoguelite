using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop
{
    public interface IMetaShopView
    {
        event Action<string> PurchaseClicked;

        void SetBalance(int balance);

        void SetRows(IReadOnlyList<MetaShopRowPresentation> rows);
    }
}
