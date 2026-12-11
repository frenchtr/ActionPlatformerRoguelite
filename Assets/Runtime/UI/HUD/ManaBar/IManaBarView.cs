namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ManaBar
{
    public interface IManaBarView
    {
        void AnimateTo(float percentage);
        void SetTo(float percentage);
        void FlashDenied(float percentage);
    }
}
