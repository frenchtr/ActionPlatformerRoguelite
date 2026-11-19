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
                Time.timeScale = 0f;
                return;
            }

            // Clear leftover overlays (e.g. Offering) so Victory/Defeat is alone on top.
            while (this.uiService.OverlayCount > 0)
            {
                this.uiService.PopOverlay();
            }

            this.uiService.Show(this);
            this.transform.SetAsLastSibling();
            Time.timeScale = 0f;
        }

        private void OnReturnClicked()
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

            // Victory: stay in the current world and walk Boss → Gate → Hub.
            // Death: unload the encounter chain and return to Hub.
            if (this.pendingOutcome == RunOutcome.Death)
            {
                _ = this.RecoverFromDeathAsync();
            }
        }

        private async Task RecoverFromDeathAsync()
        {
            var controller = this.ResolveRunController();
            if (controller != null)
            {
                await controller.RecoverFromDeathAsync();
                return;
            }

            RunSceneLoader.LoadHub();
        }

        private RunController ResolveRunController()
        {
            if (this.runController != null)
            {
                return this.runController;
            }

            if (GameplaySceneContext.TryGet(out var context))
            {
                context.ResolveMissingReferences();
                this.runController = context.RunController;
            }

            return this.runController;
        }
    }
}
