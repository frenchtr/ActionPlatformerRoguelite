using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering
{
    public interface IOfferingMenuView
    {
        event Action<int> OfferingChosen;

        event Action<int> RerollChosen;

        /// <summary>
        /// Raised when UI/Cancel is pressed after the entrance, on a visit the player can leave.
        /// </summary>
        event Action BackChosen;

        bool IsVisible { get; }

        void Show(IReadOnlyList<OfferingPresentation> offerings);

        void SetRerollAvailable(IReadOnlyList<bool> available);

        void ReplaceCard(int index, OfferingPresentation presentation, bool rerollAvailable);

        void Hide();
    }
}
