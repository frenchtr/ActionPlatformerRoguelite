using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.RoomClearedBanner
{
    public sealed class RoomClearedBannerPresenter
    {
        private readonly IRoomClearedBannerView view;
        private readonly ISignalBus signalBus;

        public RoomClearedBannerPresenter(IRoomClearedBannerView view, ISignalBus signalBus)
        {
            this.view = view;
            this.signalBus = signalBus;
        }

        public void Initialize()
        {
            this.signalBus.Subscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.view.Reset();
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.view.Reset();
        }

        private void OnRoomCleared(RoomClearedSignal signal)
        {
            if (signal.SuppressGoldReward || signal.SuppressClearFanfare)
            {
                return;
            }

            if (this.view.IsPlaying)
            {
                return;
            }

            this.view.Play();
        }
    }
}
