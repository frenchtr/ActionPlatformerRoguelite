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

        private void Awake()
        {
            this.presenter = new RunSummaryPresenter(
                this.view,
                this.signalBus,
                onShowRequested: this.ShowSummary,
                onReturnToHub: RunSceneLoader.LoadHub);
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

            // Pause exclusively via UIController (pausesGameplay) so restore cannot
            // capture an already-zeroed timeScale from a prior direct assignment.
            controller.PushOverlay(this);
            this.transform.SetAsLastSibling();
        }

        private UIController ResolveController()
        {
            if (this.uiRoot != null)
            {
                return this.uiRoot.Controller;
            }

            var root = UnityEngine.Object.FindFirstObjectByType<UIRoot>();
            return root != null ? root.Controller : null;
        }
    }
}
