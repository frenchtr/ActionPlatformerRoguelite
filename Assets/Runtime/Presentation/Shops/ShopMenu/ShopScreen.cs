using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops.ShopMenu
{
    /// <summary>
    /// Passive Shop screen. Renders the open Shops visit and forwards buy and leave intent.
    /// The visit and its rules live in Application Shops; this screen keeps no visit state.
    /// </summary>
    public sealed class ShopScreen : UIScreen
    {
        [SerializeField]
        private ShopMenuView view;

        [SerializeField]
        private ShopsService shopsService;

        [SerializeField]
        private UIRoot uiRoot;

        [SerializeField]
        private UIService uiService;

        private IShops boundShops;

        public bool IsShowingShop
        {
            get
            {
                var shops = this.ResolveShops();
                return shops != null && shops.IsOpen && this.gameObject.activeSelf;
            }
        }

        public string OpenShopId => this.ResolveShops()?.OpenShopId;

        public int OpenStockCount => this.ResolveShops()?.StockCount ?? 0;

        public int OpenGold => this.ResolveShops()?.GoldOnHand ?? 0;

        public string DescribeOpenStock()
        {
            var shops = this.ResolveShops();
            if (shops == null || !shops.IsOpen)
            {
                return shops == null ? "Shops service not bound." : "No shop visit open.";
            }

            var stock = shops.Stock;
            var sb = new StringBuilder();
            sb.Append($"shopId={shops.OpenShopId} gold={shops.GoldOnHand} | ");
            for (var i = 0; i < stock.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(" | ");
                }

                var item = stock[i];
                var name = item?.Choice?.DisplayName ?? "(null)";
                var sold = item != null && item.IsSold ? "sold" : $"price={shops.GetPrice(i)}";
                sb.Append($"{i}:{name}({sold})");
            }

            return sb.ToString();
        }

        public bool TryBuyItem(int index)
        {
            return this.ResolveShops()?.TryPurchase(index) ?? false;
        }

        public void CloseOpenShop()
        {
            this.ResolveShops()?.Leave();
        }

        public bool TryGetOpenStock(int index, out int price, out bool sold)
        {
            price = 0;
            sold = false;
            var shops = this.ResolveShops();
            if (shops == null)
            {
                return false;
            }

            return shops.TryGetStock(index, out price, out sold);
        }

        private void Awake()
        {
            // Hide content only — ShopMenuView must not deactivate this UIScreen host.
            this.view?.Hide();
        }

        private void OnDestroy()
        {
            this.UnbindShops();
        }

        protected override void OnShown()
        {
            var shops = this.ResolveShops();
            if (shops == null)
            {
                Debug.LogError(
                    "[ShopScreen] Cannot open shop: Shops service is not bound. Closing overlay.",
                    this);
                this.RequestClose();
                return;
            }

            if (!shops.IsOpen)
            {
                Debug.LogError(
                    "[ShopScreen] Cannot open shop: no open shop visit. Closing overlay.",
                    this);
                this.RequestClose();
                return;
            }

            if (this.view == null)
            {
                Debug.LogError(
                    "[ShopScreen] Cannot open shop: missing view. Closing overlay.",
                    this);
                this.RequestClose();
                return;
            }

            this.BindShops(shops);
            this.view.Show(this.BuildPresentations(shops), shops.GoldOnHand);
        }

        protected override void OnHidden()
        {
            this.view?.Hide();
            this.UnbindShops();

            var shops = this.ResolveShops();
            if (shops != null && shops.IsOpen)
            {
                shops.Leave();
            }
        }

        private IShops ResolveShops()
        {
            return this.shopsService != null ? (IShops)this.shopsService : ShopsAccess.Current;
        }

        private void BindShops(IShops shops)
        {
            if (!ReferenceEquals(this.boundShops, shops))
            {
                this.UnbindShops();
                this.boundShops = shops;
                shops.StateChanged += this.OnShopsStateChanged;
            }

            if (this.view != null)
            {
                this.view.ItemChosen -= this.OnItemChosen;
                this.view.LeaveChosen -= this.OnLeaveChosen;
                this.view.ItemChosen += this.OnItemChosen;
                this.view.LeaveChosen += this.OnLeaveChosen;
            }
        }

        private void UnbindShops()
        {
            if (this.boundShops != null)
            {
                this.boundShops.StateChanged -= this.OnShopsStateChanged;
                this.boundShops = null;
            }

            if (this.view != null)
            {
                this.view.ItemChosen -= this.OnItemChosen;
                this.view.LeaveChosen -= this.OnLeaveChosen;
            }
        }

        private void OnItemChosen(int index)
        {
            this.ResolveShops()?.TryPurchase(index);
        }

        private void OnLeaveChosen()
        {
            this.ResolveShops()?.Leave();
        }

        private void OnShopsStateChanged()
        {
            var shops = this.ResolveShops();
            if (shops == null)
            {
                return;
            }

            if (!shops.IsOpen)
            {
                this.RequestClose();
                return;
            }

            if (this.view != null && this.isActiveAndEnabled)
            {
                this.view.Refresh(this.BuildPresentations(shops), shops.GoldOnHand);
            }
        }

        private ShopPresentation[] BuildPresentations(IShops shops)
        {
            var stock = shops.Stock;
            var gold = shops.GoldOnHand;
            var presentations = new ShopPresentation[stock.Count];
            for (var i = 0; i < stock.Count; i++)
            {
                var item = stock[i];
                var offering = item.Choice;
                var price = shops.GetPrice(i);
                var view = BoonViews.ForChoice(offering);
                presentations[i] = new ShopPresentation
                {
                    Title = view.DisplayName,
                    Description = view.Description,
                    Icon = view.Icon,
                    Price = price,
                    IsSold = item.IsSold,
                    CanAfford = !item.IsSold && gold >= price,
                    Tooltip = BoonViews.Breakdown(offering, null),
                };
            }

            return presentations;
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
