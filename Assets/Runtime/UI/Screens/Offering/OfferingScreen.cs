using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering
{
    public sealed class OfferingScreen : UIScreen
    {
        [SerializeField]
        private HealthBehaviour recipient;
        [SerializeField]
        private OfferingMenuView view;
        [SerializeField]
        private ScriptableSignalBus signalBus;
        [SerializeField]
        private OfferingPool pool;
        [SerializeField]
        private OfferingPool bossRewardPool;
        [SerializeField]
        private UIRoot uiRoot;

        private OfferingMenuPresenter presenter;
        private bool useBossRewardPool;

        public OfferingPool BossRewardPool => this.bossRewardPool;

        private void Awake()
        {
            this.presenter = new OfferingMenuPresenter(
                this.view,
                this.signalBus,
                this.pool,
                this.recipient,
                onCloseRequested: this.RequestClose);
            this.presenter.Initialize();
            this.view.Hide();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }

        public void PrepareBossReward()
        {
            this.useBossRewardPool = true;
        }

        protected override void OnShown()
        {
            var overridePool = this.useBossRewardPool ? this.bossRewardPool : null;
            this.useBossRewardPool = false;
            this.presenter?.OpenChoices(overridePool);
        }

        protected override void OnHidden()
        {
            this.useBossRewardPool = false;
            this.presenter?.CloseChoices();
        }

        private void RequestClose()
        {
            var controller = this.uiRoot != null ? this.uiRoot.Controller : null;
            if (controller == null)
            {
                var root = UnityEngine.Object.FindFirstObjectByType<UIRoot>();
                controller = root != null ? root.Controller : null;
            }

            if (controller != null)
            {
                controller.PopOverlay(this);
            }
        }
    }
}
