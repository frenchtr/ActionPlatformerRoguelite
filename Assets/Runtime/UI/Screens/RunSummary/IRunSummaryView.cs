using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.RunSummary
{
    public interface IRunSummaryView
    {
        event Action ReturnToHubClicked;

        void Show(RunSummaryData summary);
        void Hide();
    }
}
