namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.BossHealthBar
{
    public interface IBossHealthBarView
    {
        void AnimateTo(float percentage);
        void SetTo(float percentage);
        void SetName(string bossName);
        void Show(bool visible);
    }
}
