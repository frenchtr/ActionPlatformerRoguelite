namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.RoomClearedBanner
{
    public interface IRoomClearedBannerView
    {
        bool IsPlaying { get; }

        void Play();

        void Reset();
    }
}
