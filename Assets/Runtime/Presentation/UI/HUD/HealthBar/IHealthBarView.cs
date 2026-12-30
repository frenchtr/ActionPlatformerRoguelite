namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.HealthBar
{
    public interface IHealthBarView
    {
        void AnimateTo(float percentage);
        void SetTo(float percentage);
        void FlashDenied(float percentage);
    }
}
