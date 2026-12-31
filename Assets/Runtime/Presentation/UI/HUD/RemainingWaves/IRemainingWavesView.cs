namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.RemainingWaves
{
    public interface IRemainingWavesView
    {
        void Show(int completed, int total, float fill, bool immediate);

        void Dismiss();

        void Hide();
    }
}
