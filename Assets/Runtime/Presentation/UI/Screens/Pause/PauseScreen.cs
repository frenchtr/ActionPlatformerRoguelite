using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Pause
{
    public sealed class PauseScreen : UIScreen
    {
        [SerializeField]
        private PauseMenuView view;

        [SerializeField]
        private PauseAudioSettingsView audioSettingsView;

        [SerializeField]
        private ScriptableAudioService audio;

        [SerializeField]
        private UIService uiService;

        [SerializeField]
        private RunController runController;

        private PauseMenuPresenter presenter;
        private PauseAudioSettingsPresenter audioSettingsPresenter;
        private bool isReturningHome;

        public bool IsReturningHome => this.isReturningHome;

        public bool IsSettingsOpen => this.audioSettingsPresenter != null && this.audioSettingsPresenter.IsOpen;

        private void Awake()
        {
            if (this.view == null)
            {
                Debug.LogError("[PauseScreen] PauseMenuView is not assigned.", this);
                return;
            }

            this.presenter = new PauseMenuPresenter(this.view, this.OnResume, this.OnReturnHome, this.OpenSettings);
            this.presenter.Initialize();

            if (this.audioSettingsView == null)
            {
                Debug.LogError("[PauseScreen] PauseAudioSettingsView is not assigned.", this);
                return;
            }

            this.audioSettingsPresenter = new PauseAudioSettingsPresenter(
                this.audioSettingsView,
                this.audio,
                new PlayerAudioSettingsPrefsStore(),
                this.CloseSettings);
            this.audioSettingsPresenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
            this.audioSettingsPresenter?.Dispose();
        }

        protected override void OnShown()
        {
            this.audioSettingsPresenter?.Hide();
            this.ShowActions();
        }

        protected override void OnHidden()
        {
            this.audioSettingsPresenter?.Hide();
            this.view?.Hide();
        }

        public void CloseSettings()
        {
            if (this.audioSettingsPresenter == null || !this.audioSettingsPresenter.IsOpen || this.isReturningHome)
            {
                return;
            }

            this.audioSettingsPresenter.Hide();
            this.ShowActions();
        }

        private void OnResume()
        {
            if (this.isReturningHome)
            {
                return;
            }

            this.Dismiss();
        }

        private void OnReturnHome()
        {
            if (this.isReturningHome)
            {
                return;
            }

            this.isReturningHome = true;
            _ = this.ReturnHomeAsync();
        }

        private void OpenSettings()
        {
            if (this.isReturningHome || this.audioSettingsPresenter == null)
            {
                return;
            }

            this.view.HideActions();
            this.audioSettingsPresenter.Present();
        }

        private void ShowActions()
        {
            var runActive = this.ResolveLifecycle()?.RunActive ?? false;
            this.presenter?.Present(runActive);
        }

        private async Task ReturnHomeAsync()
        {
            try
            {
                await PauseReturnHome.ReturnUnderCoverAsync(
                    this.ResolveLifecycle(),
                    this.SetInteractable,
                    this.Dismiss);
            }
            finally
            {
                this.isReturningHome = false;
            }
        }

        private void SetInteractable(bool interactable)
        {
            this.view?.SetInteractable(interactable);
            this.audioSettingsView?.SetInteractable(interactable);
        }

        private IRunLifecycle ResolveLifecycle()
        {
            if (this.runController == null)
            {
                this.runController = Object.FindAnyObjectByType<RunController>(FindObjectsInactive.Include);
            }

            return this.runController;
        }

        private void Dismiss()
        {
            if (this.uiService != null && this.uiService.IsBound && this.uiService.ActiveScreen == this)
            {
                this.uiService.Hide();
                return;
            }

            this.view?.Hide();
            this.gameObject.SetActive(false);
        }
    }
}
