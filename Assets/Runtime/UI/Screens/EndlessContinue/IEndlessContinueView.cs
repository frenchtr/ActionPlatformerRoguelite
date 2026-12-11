using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.EndlessContinue
{
    public interface IEndlessContinueView
    {
        event Action ContinueClicked;

        event Action ReturnToHubClicked;

        void Show();

        void Hide();
    }
}
