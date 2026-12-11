namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.RoomClearedBanner
{
    public interface IRoomClearedBannerView
    {
        bool IsPlaying { get; }

        void Play();

        void Reset();
    }
}
