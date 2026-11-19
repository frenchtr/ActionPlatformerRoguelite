using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.RunSummary
{
    public sealed class RunSummaryPresenter : IDisposable
    {
        private readonly IRunSummaryView view;
        private readonly ISignalBus signalBus;
        private readonly Action<RunSummaryData> onShowRequested;
        private readonly Action onReturnToHub;

        public RunSummaryPresenter(
            IRunSummaryView view,
            ISignalBus signalBus,
            Action<RunSummaryData> onShowRequested,
            Action onReturnToHub)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.onShowRequested = onShowRequested;
            this.onReturnToHub = onReturnToHub;
        }

        public void Initialize()
        {
            this.view.Hide();
            this.view.ReturnToHubClicked += this.OnReturnToHubClicked;
            this.signalBus.Subscribe<RunEndedSignal>(this.OnRunEnded);
        }

        public void Dispose()
        {
            this.view.ReturnToHubClicked -= this.OnReturnToHubClicked;
            this.signalBus.Unsubscribe<RunEndedSignal>(this.OnRunEnded);
        }

        public void Present(RunSummaryData summary)
        {
            this.view.Show(summary);
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            this.onShowRequested?.Invoke(signal.Summary);
        }

        private void OnReturnToHubClicked()
        {
            // Pause restore is owned by UIController via PausesGameplay.
            this.onReturnToHub?.Invoke();
        }
    }
}
