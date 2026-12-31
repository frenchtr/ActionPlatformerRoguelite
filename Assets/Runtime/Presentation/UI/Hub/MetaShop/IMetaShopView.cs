using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.MetaShop
{
    public interface IMetaShopView
    {
        event Action<string> PurchaseClicked;

        event Action CloseClicked;

        void Show();

        void Hide();

        void SetBalance(int balance);

        void SetRows(IReadOnlyList<MetaShopRowPresentation> rows);
    }
}
