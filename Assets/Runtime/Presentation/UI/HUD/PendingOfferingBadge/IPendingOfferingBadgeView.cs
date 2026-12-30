using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.PendingOfferingBadge
{
    public interface IPendingOfferingBadgeView
    {
        event Action Clicked;

        void SetPendingCount(int count);

        void SetBindingPrompt(string prompt);
    }
}
