using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.RunSummary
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
        private bool scriptedChoice;
        private bool suppressNextVictorySummary;

        public RunOutcome ShownOutcome => this.pendingOutcome;

        public void RequestReturn()
        {
            if (!this.IsVisible)
            {
                return;
            }

            this.OnReturnClicked();
        }

        private void Awake()
        {
            this.presenter = new RunSummaryPresenter(
                this.view,
                this.signalBus,
                onShowRequested: this.ShowSummary,
                onReturnToHub: this.OnReturnClicked);
            this.presenter.Initialize();
            this.view.ContinueEndlessClicked += this.OnContinueEndlessClicked;
            this.view.Hide();
        }

        private void OnDestroy()
        {
            if (this.view != null)
            {
                this.view.ContinueEndlessClicked -= this.OnContinueEndlessClicked;
            }

            this.presenter?.Dispose();
        }

        /// <summary>
        /// Scripted boss clear. <paramref name="summary"/> already includes the banked purse.
        /// Return to Hub ends the run. Continue stays in the run.
        /// </summary>
        public bool TryShowScriptedBossChoice(RunSummaryData summary)
        {
            this.scriptedChoice = true;
            this.ShowSummary(summary);
            return true;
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
            if (this.suppressNextVictorySummary && summary.Outcome == RunOutcome.Victory)
            {
                return;
            }

            this.pendingOutcome = summary.Outcome;
            Debug.Log(
                $"[RunSummaryScreen] ShowSummary outcome={summary.Outcome} kills={summary.Kills} currency={summary.CurrencyEarned}",
                this);

            this.presenter.Present(summary, this.scriptedChoice);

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

        private void OnContinueEndlessClicked()
        {
            if (!this.scriptedChoice)
            {
                return;
            }

            this.scriptedChoice = false;
            this.DismissSummary();
            ISignalBus bus = this.signalBus;
            bus?.Publish(new EndlessContinueChoiceSignal(continueRun: true));
        }

        private void OnReturnClicked()
        {
            if (this.scriptedChoice)
            {
                this.scriptedChoice = false;
                this.suppressNextVictorySummary = true;
                ISignalBus bus = this.signalBus;
                bus?.Publish(new EndlessContinueChoiceSignal(continueRun: false));
                this.suppressNextVictorySummary = false;
                this.DismissSummary();
                return;
            }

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
            await RunSummaryDeathRecovery.RecoverUnderCoverAsync(
                this.ResolveRunController(),
                interactable => this.view?.SetReturnInteractable(interactable),
                this.DismissSummary);
        }

        private RunController ResolveRunController()
        {
            if (this.runController == null)
            {
                this.runController = Object.FindAnyObjectByType<RunController>(FindObjectsInactive.Include);
            }

            return this.runController;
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
    }
}
