using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering
{
    public interface IOfferingMenuView
    {
        event Action<int> OfferingChosen;

        event Action<int> RerollChosen;

        event Action BackChosen;

        bool IsVisible { get; }

        void Show(IReadOnlyList<OfferingPresentation> offerings);

        /// <summary>
        /// Shows Go back on a visit the player can leave, such as a level-up draft.
        /// Required rewards hide it.
        /// </summary>
        void SetBackAvailable(bool available);

        void SetRerollAvailable(IReadOnlyList<bool> available);

        void ReplaceCard(int index, OfferingPresentation presentation, bool rerollAvailable);

        void Hide();
    }
}
