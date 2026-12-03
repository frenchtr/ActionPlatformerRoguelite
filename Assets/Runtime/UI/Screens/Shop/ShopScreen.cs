using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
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

        [SerializeField]
        private UIService uiService;

        [SerializeField]
        private ScriptablePlayerService playerService;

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
            if (this.presenter != null)
            {
                return;
            }

            var host = this.ResolveHost();
            var wallet = this.ResolveWallet();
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
            var fromPlayer = this.playerService?.Player?.GoldWallet;
            if (fromPlayer != null)
            {
                return fromPlayer;
            }

            if (this.runMetaBootstrap != null)
            {
                return this.runMetaBootstrap.GoldWallet;
            }

            return null;
        }

        private IOfferingHost ResolveHost()
        {
            if (this.recipientHost != null)
            {
                return this.recipientHost;
            }

            this.recipientHost = this.playerService?.Player?.OfferingHost;
            return this.recipientHost;
        }

        private void RequestClose()
        {
            if (this.uiService != null && this.uiService.IsBound && this.uiService.PopOverlay(this))
            {
                return;
            }

            var root = this.uiRoot;
            var controller = root != null ? root.Controller : null;
            controller?.PopOverlay(this);
        }
    }
}
