using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Pause
{
    public sealed class PauseScreen : UIScreen
    {
        [SerializeField]
        private PauseMenuView view;

        [SerializeField]
        private UIService uiService;

        [SerializeField]
        private RunController runController;

        private PauseMenuPresenter presenter;
        private bool isReturningHome;

        public bool IsReturningHome => this.isReturningHome;

        private void Awake()
        {
            if (this.view == null)
            {
                Debug.LogError("[PauseScreen] PauseMenuView is not assigned.", this);
                return;
            }

            this.presenter = new PauseMenuPresenter(this.view, this.OnResume, this.OnReturnHome);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }

        protected override void OnShown()
        {
            var runActive = this.ResolveLifecycle()?.RunActive ?? false;
            this.presenter?.Present(runActive);
        }

        protected override void OnHidden()
        {
            this.view?.Hide();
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

        private async Task ReturnHomeAsync()
        {
            try
            {
                await PauseReturnHome.ReturnUnderCoverAsync(
                    this.ResolveLifecycle(),
                    interactable => this.view?.SetInteractable(interactable),
                    this.Dismiss);
            }
            finally
            {
                this.isReturningHome = false;
            }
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
