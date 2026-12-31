namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.RoomClearedBanner
{
    public interface IRoomClearedBannerView
    {
        bool IsPlaying { get; }

        void Play();

        void Reset();
    }
}
