using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Application.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shop;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Shop
{
    public sealed class ShopMenuPresenter
    {
        private readonly IShopMenuView view;
        private readonly ShopStockPool stockPool;
        private readonly IShopStockLedger stockLedger;
        private readonly IGoldWallet wallet;
        private readonly IRunHost host;
        private readonly ISignalBus signalBus;
        private readonly System.Random random;
        private readonly Action onCloseRequested;

        private ShopVisit shop;
        private bool isOpen;
        private string openShopId;

        public ShopMenuPresenter(
            IShopMenuView view,
            ShopStockPool stockPool,
            IGoldWallet wallet,
            IRunHost host,
            IShopStockLedger stockLedger = null,
            System.Random random = null,
            ISignalBus signalBus = null,
            Action onCloseRequested = null)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.stockPool = stockPool ?? throw new ArgumentNullException(nameof(stockPool));
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.host = host ?? throw new ArgumentNullException(nameof(host));
            this.stockLedger = stockLedger;
            this.random = random ?? new System.Random();
            this.signalBus = signalBus;
            this.onCloseRequested = onCloseRequested;
        }

        public bool IsOpen => this.isOpen;

        public string OpenShopId => this.openShopId;

        public int StockCount => this.isOpen && this.shop != null ? this.shop.Stock.Count : 0;

        public int GoldOnHand => this.isOpen && this.shop != null ? this.shop.GoldBalance : 0;

        public bool TryGetStock(int index, out int price, out bool sold)
        {
            price = 0;
            sold = false;
            if (!this.isOpen || this.shop == null || index < 0 || index >= this.shop.Stock.Count)
            {
                return false;
            }

            var item = this.shop.Stock[index];
            if (item == null)
            {
                return false;
            }

            price = this.shop.GetPrice(index);
            sold = item.IsSold;
            return true;
        }

        public void Initialize()
        {
            this.view.ItemChosen += this.OnItemChosen;
            this.view.LeaveChosen += this.OnLeaveChosen;
        }

        public string DescribeStock()
        {
            if (!this.isOpen || this.shop == null)
            {
                return "No shop visit open.";
            }

            var stock = this.shop.Stock;
            var parts = new string[stock.Count];
            for (var i = 0; i < stock.Count; i++)
            {
                var item = stock[i];
                var name = item?.Choice?.DisplayName ?? "(null)";
                var sold = item != null && item.IsSold ? "sold" : $"price={item?.Price ?? 0}";
                parts[i] = $"{i}:{name}({sold})";
            }

            return $"shopId={this.openShopId} gold={this.shop.GoldBalance} | " + string.Join(" | ", parts);
        }

        public bool TryBuy(int index)
        {
            if (!this.isOpen || this.shop == null)
            {
                return false;
            }

            if (index < 0 || index >= this.shop.Stock.Count)
            {
                return false;
            }

            var item = this.shop.Stock[index];
            if (item == null || item.IsSold)
            {
                return false;
            }

            return this.Purchase(index);
        }

        public void Dispose()
        {
            this.view.ItemChosen -= this.OnItemChosen;
            this.view.LeaveChosen -= this.OnLeaveChosen;

            if (this.isOpen)
            {
                this.Close();
            }
        }

        public void Open(string shopId)
        {
            if (this.isOpen)
            {
                return;
            }

            if (string.IsNullOrEmpty(shopId))
            {
                shopId = "Shop";
            }

            var stock = this.ResolveStock(shopId);
            if (stock.Count == 0)
            {
                UnityEngine.Debug.LogWarning("ShopMenuPresenter: stock pool drew no items.");
                this.onCloseRequested?.Invoke();
                return;
            }

            this.openShopId = shopId;
            this.shop = new ShopVisit(this.wallet, this.host, stock, this.RestockSlot);
            this.isOpen = true;
            this.shop.RestockSoldSlots();
            this.view.Show(this.BuildPresentations(), this.shop.GoldBalance);
        }

        public void Close()
        {
            if (!this.isOpen)
            {
                this.view.Hide();
                return;
            }

            this.isOpen = false;
            // Drop the visit wrapper only — ledger keeps sold state for this shop id.
            this.shop = null;
            this.openShopId = null;
            this.view.Hide();
        }

        private IReadOnlyList<ShopStockItem> ResolveStock(string shopId)
        {
            if (this.stockLedger != null)
            {
                return this.stockLedger.GetOrCreate(
                    shopId,
                    () => this.stockPool.Draw(this.host, this.random));
            }

            return this.stockPool.Draw(this.host, this.random);
        }

        private void OnItemChosen(int index)
        {
            this.Purchase(index);
        }

        private bool Purchase(int index)
        {
            if (!this.isOpen || this.shop == null)
            {
                return false;
            }

            var stockBefore = this.shop.Stock;
            var choice = index >= 0 && index < stockBefore.Count
                ? stockBefore[index]?.Choice
                : null;

            if (!this.shop.TryBuy(index))
            {
                this.signalBus?.Publish(new ShopPurchaseFailedSignal { Index = index });
                this.view.Refresh(this.BuildPresentations(), this.shop.GoldBalance);
                return false;
            }

            if (choice != null && choice.IsBoon && this.signalBus != null)
            {
                this.signalBus.Publish(new BoonGrantedSignal
                {
                    Id = BoonIds.Of(choice.Boon),
                    DisplayName = choice.DisplayName,
                    Description = choice.Description,
                    Icon = choice.Icon,
                    Source = RunChoiceSource.Shop,
                });
            }

            this.view.Refresh(this.BuildPresentations(), this.shop.GoldBalance);
            return true;
        }

        private void RestockSlot(ShopStockItem item)
        {
            if (this.shop == null)
            {
                return;
            }

            this.stockPool.TryRestockSlot(item, this.host, this.random, this.shop.Stock);
        }

        private void OnLeaveChosen()
        {
            if (!this.isOpen)
            {
                return;
            }

            this.Close();
            this.onCloseRequested?.Invoke();
        }

        private IReadOnlyList<ShopPresentation> BuildPresentations()
        {
            var stock = this.shop.Stock;
            var presentations = new ShopPresentation[stock.Count];
            var gold = this.shop.GoldBalance;

            for (var i = 0; i < stock.Count; i++)
            {
                var item = stock[i];
                var offering = item.Choice;
                var price = this.shop.GetPrice(i);
                presentations[i] = new ShopPresentation
                {
                    Title = offering?.DisplayName,
                    Description = offering?.Description,
                    Icon = offering?.Icon,
                    Price = price,
                    IsSold = item.IsSold,
                    CanAfford = !item.IsSold && gold >= price,
                };
            }

            return presentations;
        }
    }
}
