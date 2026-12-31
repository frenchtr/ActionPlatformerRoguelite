namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Vitals.HealthBar
{
    public interface IHealthBarView
    {
        void AnimateTo(float percentage);
        void SetTo(float percentage);
        void FlashDenied(float percentage);
    }
}
