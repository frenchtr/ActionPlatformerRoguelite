using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.EventDialog
{
    public interface IEventDialogView
    {
        event Action<int> OptionChosen;

        bool IsVisible { get; }

        void Show(string line, IReadOnlyList<string> options);

        void Hide();
    }
}
