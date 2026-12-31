using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Application.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Shop
{
    public sealed class ShopScreen : UIScreen
    {
        [SerializeField]
        private RunHostBehaviour recipientHost;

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

        [SerializeField]
        private RewardService rewardService;

        private ShopMenuPresenter presenter;
        private string pendingShopId = "Shop";

        public bool IsShowingShop => this.presenter != null && this.presenter.IsOpen;

        public string OpenShopId => this.presenter != null ? this.presenter.OpenShopId : null;

        public string DescribeOpenStock() =>
            this.presenter != null ? this.presenter.DescribeStock() : "Shop presenter not ready.";

        public bool TryBuyItem(int index) =>
            this.presenter != null && this.presenter.TryBuy(index);

        public void CloseOpenShop()
        {
            this.RequestClose();
        }

        public int OpenStockCount => this.presenter != null ? this.presenter.StockCount : 0;

        public int OpenGold => this.presenter != null ? this.presenter.GoldOnHand : 0;

        public bool TryGetOpenStock(int index, out int price, out bool sold)
        {
            price = 0;
            sold = false;
            return this.presenter != null && this.presenter.TryGetStock(index, out price, out sold);
        }

        private void Awake()
        {
            this.EnsurePresenter();
            // Hide content only — ShopMenuView must not deactivate this UIScreen host.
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
            if (this.presenter == null)
            {
                Debug.LogError(
                    $"[ShopScreen] Cannot open shop: {this.DescribeMissingDependencies()}. Closing overlay.",
                    this);
                this.RequestClose();
                return;
            }

            this.presenter.Open(this.pendingShopId);
        }

        private string DescribeMissingDependencies()
        {
            var missing = new System.Collections.Generic.List<string>();
            if (this.view == null)
            {
                missing.Add("view");
            }

            if (this.stockPool == null)
            {
                missing.Add("stockPool");
            }

            if (this.ResolveWallet() == null)
            {
                missing.Add("gold wallet (playerService / runMetaBootstrap)");
            }

            if (this.ResolveHost() == null)
            {
                missing.Add("offering host (recipientHost / playerService)");
            }

            if (this.rewardService == null)
            {
                missing.Add("rewardService");
            }

            return missing.Count > 0 ? "missing " + string.Join(", ", missing) : "unknown";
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
            if (this.stockPool == null || this.view == null || wallet == null || host == null || this.rewardService == null)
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
                onCloseRequested: this.RequestClose,
                rewards: this.rewardService);
            this.presenter.Initialize();
            this.BindShops();
        }

        private void BindShops()
        {
            ShopsAccess.Bind(new ShopsVisit(
                shopId =>
                {
                    this.PrepareVisit(shopId);
                    if (this.uiService != null && this.uiService.IsBound)
                    {
                        return this.uiService.PushShop(shopId);
                    }

                    this.presenter.Open(shopId);
                    return this.presenter.IsOpen;
                },
                this.presenter.TryBuy,
                () => this.presenter.Close(),
                () => this.stockLedger?.Clear(),
                () => this.presenter.IsOpen,
                () => this.presenter.OpenShopId));
        }

        private IGoldWallet ResolveWallet()
        {
            var fromRuns = RunGoldAccess.Wallet;
            if (fromRuns != null)
            {
                return fromRuns;
            }

            if (this.runMetaBootstrap != null)
            {
                return this.runMetaBootstrap.GoldWallet;
            }

            return null;
        }

        private IRunHost ResolveHost()
        {
            if (this.recipientHost != null)
            {
                return this.recipientHost;
            }

            this.recipientHost = RunHostAccess.FromPlayer(this.playerService?.Player);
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
