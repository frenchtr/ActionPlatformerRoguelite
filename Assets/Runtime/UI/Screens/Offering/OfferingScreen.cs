using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering
{
    public sealed class OfferingScreen : UIScreen
    {
        [SerializeField]
        private OfferingHostBehaviour recipientHost;
        [SerializeField]
        private OfferingMenuView view;
        [SerializeField]
        private ScriptableSignalBus signalBus;
        [SerializeField]
        private CompositeOfferingPool pool;
        [SerializeField]
        private CompositeOfferingPool bossRewardPool;
        [SerializeField]
        private CompositeOfferingPool eliteRewardPool;
        [SerializeField]
        private UIRoot uiRoot;

        private OfferingMenuPresenter presenter;
        private bool useBossRewardPool;
        private bool useEliteRewardPool;

        public CompositeOfferingPool BossRewardPool => this.bossRewardPool;

        public CompositeOfferingPool EliteRewardPool => this.eliteRewardPool;

        private void Awake()
        {
            this.EnsurePresenter();
            this.view.Hide();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }

        public void PrepareBossReward()
        {
            this.useBossRewardPool = true;
            this.useEliteRewardPool = false;
        }

        public void PrepareEliteReward()
        {
            this.useEliteRewardPool = true;
            this.useBossRewardPool = false;
        }

        protected override void OnShown()
        {
            this.EnsurePresenter();
            CompositeOfferingPool overridePool = null;
            if (this.useEliteRewardPool)
            {
                overridePool = this.eliteRewardPool;
            }
            else if (this.useBossRewardPool)
            {
                overridePool = this.bossRewardPool;
            }

            this.useBossRewardPool = false;
            this.useEliteRewardPool = false;
            this.presenter?.OpenChoices(overridePool);
        }

        private void EnsurePresenter()
        {
            var host = this.ResolveHost();
            if (this.presenter != null)
            {
                this.presenter.Dispose();
                this.presenter = null;
            }

            if (this.pool == null || this.view == null || this.signalBus == null)
            {
                return;
            }

            this.presenter = new OfferingMenuPresenter(
                this.view,
                this.signalBus,
                this.pool,
                host,
                onCloseRequested: this.RequestClose);
            this.presenter.Initialize();
        }

        private IOfferingHost ResolveHost()
        {
            if (this.recipientHost != null)
            {
                return this.recipientHost;
            }

            this.recipientHost = UnityEngine.Object.FindFirstObjectByType<OfferingHostBehaviour>();
            return this.recipientHost;
        }

        protected override void OnHidden()
        {
            this.useBossRewardPool = false;
            this.useEliteRewardPool = false;
            this.presenter?.CloseChoices();
        }

        private void RequestClose()
        {
            var root = this.ResolveUiRoot();
            var controller = root != null ? root.Controller : null;

            if (controller != null)
            {
                controller.PopOverlay(this);
            }

            root?.NotifyOfferingClosed();
        }

        private UIRoot ResolveUiRoot()
        {
            if (this.uiRoot != null)
            {
                return this.uiRoot;
            }

            return UnityEngine.Object.FindFirstObjectByType<UIRoot>();
        }
    }
}
