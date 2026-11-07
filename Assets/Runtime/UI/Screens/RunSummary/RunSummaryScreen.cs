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
                onReturnToHub: SceneFlow.LoadHub);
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
            var controller = this.ResolveController();
            if (controller == null)
            {
                this.presenter.Present(summary);
                this.gameObject.SetActive(true);
                return;
            }

            this.presenter.Present(summary);
            controller.Show(this);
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
