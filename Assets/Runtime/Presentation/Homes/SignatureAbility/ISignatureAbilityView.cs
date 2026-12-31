using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Homes.SignatureAbility
{
    public interface ISignatureAbilityView
    {
        event Action<string> EquipClicked;

        event Action CloseClicked;

        void Show();

        void Hide();

        void SetStatus(string status);

        void SetRows(IReadOnlyList<SignatureAbilityRowPresentation> rows);
    }
}
