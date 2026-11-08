using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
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
        private GoldWallet wallet;

        [SerializeField]
        private UIRoot uiRoot;

        private ShopMenuPresenter presenter;

        private void Awake()
        {
            this.EnsurePresenter();
            this.view?.Hide();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }

        protected override void OnShown()
        {
            this.EnsurePresenter();
            this.presenter?.Open();
        }

        protected override void OnHidden()
        {
            this.presenter?.Close();
        }

        private void EnsurePresenter()
        {
            var host = this.ResolveHost();
            if (this.presenter != null)
            {
                this.presenter.Dispose();
                this.presenter = null;
            }

            if (this.stockPool == null || this.view == null || this.wallet == null || host == null)
            {
                return;
            }

            this.presenter = new ShopMenuPresenter(
                this.view,
                this.stockPool,
                this.wallet,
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

            return UnityEngine.Object.FindFirstObjectByType<UIRoot>();
        }
    }
}
