using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.OfferingMenu
{
    public interface IOfferingMenuView
    {
        event Action<int> OfferingChosen;

        bool IsVisible { get; }

        void Show(IReadOnlyList<OfferingPresentation> offerings);

        void Hide();
    }
}
