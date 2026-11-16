using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Shop
{
    public sealed class ShopScreen : UIScreen
    {
        [SerializeField]
        private OfferingHostBehaviour recipientHost;

        [SerializeField]
        private ShopMenuView view;

        [SerializeField]
        private ShopStockPool stockPool;

        [SerializeField]
        private ShopStockLedger stockLedger;

        [SerializeField]
        private RunMetaBootstrap runMetaBootstrap;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private UIRoot uiRoot;

        private ShopMenuPresenter presenter;
        private string pendingShopId = "Shop";

        private void Awake()
        {
            this.EnsurePresenter();
            this.view?.Hide();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }

        /// <summary>
        /// Sets which shop room's ledger entry to open. Call before the overlay is shown.
        /// </summary>
        public void PrepareVisit(string shopId)
        {
            this.pendingShopId = string.IsNullOrEmpty(shopId) ? "Shop" : shopId;
        }

        protected override void OnShown()
        {
            this.EnsurePresenter();
            this.presenter?.Open(this.pendingShopId);
        }

        protected override void OnHidden()
        {
            this.presenter?.Close();
        }

        private void EnsurePresenter()
        {
            var host = this.ResolveHost();
            var wallet = this.ResolveWallet();
            if (this.presenter != null)
            {
                this.presenter.Dispose();
                this.presenter = null;
            }

            if (this.stockPool == null || this.view == null || wallet == null || host == null)
            {
                return;
            }

            this.presenter = new ShopMenuPresenter(
                this.view,
                this.stockPool,
                wallet,
                host,
                this.stockLedger,
                signalBus: this.signalBus,
                onCloseRequested: this.RequestClose);
            this.presenter.Initialize();
        }

        private IGoldWallet ResolveWallet()
        {
            if (this.runMetaBootstrap == null)
            {
                this.runMetaBootstrap = UnityEngine.Object.FindAnyObjectByType<RunMetaBootstrap>();
            }

            return this.runMetaBootstrap != null ? this.runMetaBootstrap.GoldWallet : null;
        }

        private IOfferingHost ResolveHost()
        {
            if (this.recipientHost != null)
            {
                return this.recipientHost;
            }

            this.recipientHost = UnityEngine.Object.FindAnyObjectByType<OfferingHostBehaviour>();
            return this.recipientHost;
        }

        private void RequestClose()
        {
            var root = this.ResolveUiRoot();
            var controller = root != null ? root.Controller : null;

            if (controller != null)
            {
                controller.PopOverlay(this);
            }
        }

        private UIRoot ResolveUiRoot()
        {
            if (this.uiRoot != null)
            {
                return this.uiRoot;
            }

            return UnityEngine.Object.FindAnyObjectByType<UIRoot>();
        }
    }
}
