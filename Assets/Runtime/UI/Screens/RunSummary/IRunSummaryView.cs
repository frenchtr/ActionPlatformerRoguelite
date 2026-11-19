using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.RunSummary
{
    public interface IRunSummaryView
    {
        event Action ReturnToHubClicked;

        void Show(RunSummaryData summary);
        void Hide();

        /// <summary>Disable the return button while death recovery reloads Hub under cover of this screen.</summary>
        void SetReturnInteractable(bool interactable);
    }
}
