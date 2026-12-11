using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.PendingOfferingBadge
{
    public interface IPendingOfferingBadgeView
    {
        event Action Clicked;

        void SetPendingCount(int count);

        void SetBindingPrompt(string prompt);
    }
}
