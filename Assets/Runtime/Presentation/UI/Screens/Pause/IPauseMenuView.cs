using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Pause
{
    public interface IPauseMenuView
    {
        event Action ResumeClicked;

        event Action SettingsClicked;

        event Action ReturnHomeClicked;

        void Show(bool showReturnHome);

        void Hide();

        void SetInteractable(bool interactable);
    }
}
