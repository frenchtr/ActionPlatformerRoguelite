using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Runs.RunSummary
{
    public interface IRunSummaryView
    {
        event Action CloseClicked;

        event Action ContinueEndlessClicked;

        void Show(RunSummaryPresentation presentation);
        void Hide();

        /// <summary>Disable the return button while death recovery reloads Hub under cover of this screen.</summary>
        void SetReturnInteractable(bool interactable);
    }
}
