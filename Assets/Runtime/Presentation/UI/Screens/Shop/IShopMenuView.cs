using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Shop
{
    public interface IShopMenuView
    {
        event Action<int> ItemChosen;

        event Action LeaveChosen;

        bool IsVisible { get; }

        void Show(IReadOnlyList<ShopPresentation> stock, int goldBalance);

        void Refresh(IReadOnlyList<ShopPresentation> stock, int goldBalance);

        void Hide();
    }
}
