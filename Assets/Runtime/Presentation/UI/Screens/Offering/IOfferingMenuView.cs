using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Offering
{
    public interface IOfferingMenuView
    {
        event Action<int> OfferingChosen;

        event Action<int> RerollChosen;

        bool IsVisible { get; }

        void Show(IReadOnlyList<OfferingPresentation> offerings);

        void SetRerollAvailable(IReadOnlyList<bool> available);

        void ReplaceCard(int index, OfferingPresentation presentation, bool rerollAvailable);

        void Hide();
    }
}
