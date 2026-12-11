using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Pause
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
