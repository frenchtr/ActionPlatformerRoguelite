using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.BossVictoryBanner
{
    public sealed class BossVictoryBannerPresenter
    {
        private readonly IBossVictoryBannerView view;
        private readonly ISignalBus signalBus;

        public BossVictoryBannerPresenter(IBossVictoryBannerView view, ISignalBus signalBus)
        {
            this.view = view;
            this.signalBus = signalBus;
        }

        public void Initialize()
        {
            this.signalBus.Subscribe<BossVictoryFanfareRequestedSignal>(this.OnRequested);
            this.view.Reset();
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<BossVictoryFanfareRequestedSignal>(this.OnRequested);
            this.view.Reset();
        }

        private void OnRequested(BossVictoryFanfareRequestedSignal signal)
        {
            signal.Request?.Accept();
            if (this.view.IsPlaying)
            {
                return;
            }

            this.view.Play(this.PublishFinished);
        }

        private void PublishFinished()
        {
            this.signalBus.Publish(new BossVictoryFanfareFinishedSignal());
        }
    }
}
