using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EndlessContinue
{
    public interface IEndlessContinueView
    {
        event Action ContinueClicked;

        event Action ReturnToHubClicked;

        void Show();

        void Hide();
    }
}
