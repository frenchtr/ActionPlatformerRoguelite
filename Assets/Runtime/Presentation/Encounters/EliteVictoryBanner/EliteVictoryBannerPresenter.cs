using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Elite;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.EliteVictoryBanner
{
    public sealed class EliteVictoryBannerPresenter
    {
        private readonly IEliteVictoryBannerView view;
        private readonly ISignalBus signalBus;

        public EliteVictoryBannerPresenter(IEliteVictoryBannerView view, ISignalBus signalBus)
        {
            this.view = view;
            this.signalBus = signalBus;
        }

        public void Initialize()
        {
            this.signalBus.Subscribe<EliteVictoryFanfareRequestedSignal>(this.OnRequested);
            this.view.Reset();
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<EliteVictoryFanfareRequestedSignal>(this.OnRequested);
            this.view.Reset();
        }

        private void OnRequested(EliteVictoryFanfareRequestedSignal signal)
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
            this.signalBus.Publish(new EliteVictoryFanfareFinishedSignal());
        }
    }
}
