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
        private UIRoot uiRoot;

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

            var controller = this.ResolveController();
            this.presenter.Present(summary);

            if (controller == null)
            {
                // Fallback when UIRoot is missing: still show in-place over the run scene.
                this.gameObject.SetActive(true);
                this.transform.SetAsLastSibling();
                Time.timeScale = 0f;
                return;
            }

            // Clear leftover overlays (e.g. Offering) so Victory/Defeat is alone on top.
            while (controller.OverlayCount > 0)
            {
                controller.PopOverlay();
            }

            controller.PushOverlay(this);
            this.transform.SetAsLastSibling();
            Time.timeScale = 0f;
        }

        private void OnReturnClicked()
        {
            var controller = this.ResolveController();
            if (controller != null)
            {
                controller.PopOverlay(this);
            }
            else
            {
                this.view?.Hide();
                this.gameObject.SetActive(false);
            }

            // Victory: stay in the current world and walk Boss → Gate → Hub.
            // Death: hard-reset back to Hub.
            if (this.pendingOutcome == RunOutcome.Death)
            {
                RunSceneLoader.LoadHub();
            }
        }

        private UIController ResolveController()
        {
            if (this.uiRoot != null)
            {
                return this.uiRoot.Controller;
            }

            var root = UnityEngine.Object.FindAnyObjectByType<UIRoot>();
            return root != null ? root.Controller : null;
        }
    }
}
