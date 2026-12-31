using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Runs.EndlessContinue
{
    public interface IEndlessContinueView
    {
        event Action ContinueClicked;

        event Action ReturnToHubClicked;

        void Show();

        void Hide();
    }
}
