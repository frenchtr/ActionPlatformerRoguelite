using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.EventDialog
{
    public interface IEventDialogView
    {
        event Action<int> OptionChosen;

        bool IsVisible { get; }

        void Show(
            string speaker,
            string role,
            string line,
            string verb,
            IReadOnlyList<string> options,
            EventDialogTrade trade = default);

        void Hide();
    }
}
