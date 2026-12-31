using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Pause
{
    public sealed class PauseMenuPresenter : IDisposable
    {
        private readonly IPauseMenuView view;
        private readonly Action onResume;
        private readonly Action onSettings;
        private readonly Action onReturnHome;

        public PauseMenuPresenter(IPauseMenuView view, Action onResume, Action onReturnHome, Action onSettings = null)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.onResume = onResume;
            this.onSettings = onSettings;
            this.onReturnHome = onReturnHome;
        }

        public void Initialize()
        {
            this.view.ResumeClicked += this.OnResumeClicked;
            this.view.SettingsClicked += this.OnSettingsClicked;
            this.view.ReturnHomeClicked += this.OnReturnHomeClicked;
            this.view.Hide();
        }

        public void Dispose()
        {
            this.view.ResumeClicked -= this.OnResumeClicked;
            this.view.SettingsClicked -= this.OnSettingsClicked;
            this.view.ReturnHomeClicked -= this.OnReturnHomeClicked;
        }

        public void Present(bool showReturnHome)
        {
            this.view.Show(showReturnHome);
        }

        private void OnResumeClicked()
        {
            this.onResume?.Invoke();
        }

        private void OnSettingsClicked()
        {
            this.onSettings?.Invoke();
        }

        private void OnReturnHomeClicked()
        {
            this.onReturnHome?.Invoke();
        }
    }
}
