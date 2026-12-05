using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar
{
    public interface IExperienceBarView
    {
        event Action PendingOfferingsClicked;

        void AnimateTo(float percentage);
        void AnimateLevelUp(float settlePercentage);
        void SetTo(float percentage);
        void SetLevel(int level);
        void SetPendingOfferingCount(int count);
    }
}
