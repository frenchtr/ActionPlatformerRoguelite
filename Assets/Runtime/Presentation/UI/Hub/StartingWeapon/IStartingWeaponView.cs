using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.StartingWeapon
{
    public interface IStartingWeaponView
    {
        event Action<string> EquipClicked;

        event Action CloseClicked;

        void Show();

        void Hide();

        void SetRows(IReadOnlyList<StartingWeaponRowPresentation> rows);
    }
}
