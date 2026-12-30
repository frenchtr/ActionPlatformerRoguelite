namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.ExperienceBar
{
    public interface IExperienceBarView
    {
        void AnimateTo(float percentage);
        void AnimateLevelUp(float settlePercentage);
        void SetTo(float percentage);
        void SetLevel(int level);
    }
}
