namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.BossHealthBar
{
    public interface IBossHealthBarView
    {
        void AnimateTo(float percentage);
        void SetTo(float percentage);
        void SetName(string bossName);
        void Show(bool visible);
    }
}
