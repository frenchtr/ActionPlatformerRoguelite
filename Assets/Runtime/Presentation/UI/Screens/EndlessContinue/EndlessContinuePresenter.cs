using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EndlessContinue
{
    public sealed class EndlessContinuePresenter : IDisposable
    {
        private readonly IEndlessContinueView view;
        private readonly Action onContinue;
        private readonly Action onReturnToHub;

        public EndlessContinuePresenter(
            IEndlessContinueView view,
            Action onContinue,
            Action onReturnToHub)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.onContinue = onContinue;
            this.onReturnToHub = onReturnToHub;
        }

        public void Initialize()
        {
            this.view.Hide();
            this.view.ContinueClicked += this.OnContinueClicked;
            this.view.ReturnToHubClicked += this.OnReturnToHubClicked;
        }

        public void Show()
        {
            this.view.Show();
        }

        public void Dispose()
        {
            this.view.ContinueClicked -= this.OnContinueClicked;
            this.view.ReturnToHubClicked -= this.OnReturnToHubClicked;
        }

        private void OnContinueClicked()
        {
            this.onContinue?.Invoke();
        }

        private void OnReturnToHubClicked()
        {
            this.onReturnToHub?.Invoke();
        }
    }
}
