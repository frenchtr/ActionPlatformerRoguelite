using TravisRFrench.ActionPlatformerRoguelite.Application.Room;
using TravisRFrench.ActionPlatformerRoguelite.Content.Room;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Room;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Room;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.RoomClearedBanner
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
