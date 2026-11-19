using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.RunSummary
{
    public sealed class RunSummaryScreen : UIScreen
    {
        [SerializeField]
        private RunSummaryView view;
        [SerializeField]
        private ScriptableSignalBus signalBus;
        [SerializeField]
        private UIService uiService;
        [SerializeField]
        private RunController runController;

        [SerializeField]
        private ApplicationService applicationService;

        private RunSummaryPresenter presenter;
        private RunOutcome pendingOutcome;

        private void Awake()
        {
            this.presenter = new RunSummaryPresenter(
                this.view,
                this.signalBus,
                onShowRequested: this.ShowSummary,
                onReturnToHub: this.OnReturnClicked);
            this.presenter.Initialize();
            this.view.Hide();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }

        protected override void OnShown()
        {
            // Content is applied via Present before/during Show.
        }

        protected override void OnHidden()
        {
            this.view?.Hide();
        }

        private void ShowSummary(RunSummaryData summary)
        {
            this.pendingOutcome = summary.Outcome;
            Debug.Log(
                $"[RunSummaryScreen] ShowSummary outcome={summary.Outcome} kills={summary.Kills} currency={summary.CurrencyEarned}",
                this);

            this.presenter.Present(summary);

            if (this.uiService == null || !this.uiService.IsBound)
            {
                // Fallback when UI service is unbound: still show in-place over the run scene.
                this.gameObject.SetActive(true);
                this.transform.SetAsLastSibling();
                return;
            }

            // Clear leftover overlays (e.g. Offering) so Victory/Defeat is alone on top.
            while (this.uiService.OverlayCount > 0)
            {
                this.uiService.PopOverlay();
            }

            this.uiService.Show(this);
            this.transform.SetAsLastSibling();
        }

        private void OnReturnClicked()
        {
            // Victory: stay in the current world and walk Boss → Gate → Hub.
            // Death: keep this screen up as a cover while Hub reloads, then dismiss.
            if (this.pendingOutcome == RunOutcome.Death)
            {
                _ = this.RecoverFromDeathUnderCoverAsync();
                return;
            }

            this.DismissSummary();
        }

        private async Task RecoverFromDeathUnderCoverAsync()
        {
            this.view?.SetReturnInteractable(false);
            try
            {
                var lifecycle = this.ResolveRunLifecycle();
                if (lifecycle != null)
                {
                    await lifecycle.RecoverFromDeathAsync();
                }

                // One frame so Cinemachine / KCC settle while the summary still covers the void.
                await Task.Yield();
            }
            finally
            {
                this.DismissSummary();
            }
        }

        private void DismissSummary()
        {
            if (this.uiService != null && this.uiService.IsBound)
            {
                this.uiService.Hide();
            }
            else
            {
                this.view?.Hide();
                this.gameObject.SetActive(false);
            }
        }

        private IRunLifecycle ResolveRunLifecycle()
        {
            if (this.runController != null)
            {
                return this.runController;
            }

            if (this.applicationService == null)
            {
                this.applicationService = ApplicationManager.Instance?.Service;
            }

            var lifecycle = this.applicationService?.RunLifecycle;
            this.runController = lifecycle as RunController;
            return lifecycle;
        }
    }
}
