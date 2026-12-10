namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.RemainingWaves
{
    public interface IRemainingWavesView
    {
        void Show(int remaining, int total, float fill, bool immediate);

        void Hide();
    }
}
