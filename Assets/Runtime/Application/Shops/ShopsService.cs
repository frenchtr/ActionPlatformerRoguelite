using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shops;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Shops
{
    /// <summary>
    /// The single Application implementation behind <see cref="IShops"/>. Owns the live
    /// visit: stock draw and ledger reuse, Gold spend, Reward grant, Restock, leave, clear stock,
    /// and open state. The Shop screen only reads this state and forwards intent.
    /// A window is optional, so the counter, the debug console, and tests can run with no UI.
    /// </summary>
    [CreateAssetMenu(fileName = "Shops Service", menuName = "Scriptables/Services/Shops Service")]
    public sealed class ShopsService : ScriptableObject, IShops
    {
        [SerializeField]
        private ShopStockPool stockPool;

        [SerializeField]
        private ShopStockLedger stockLedger;

        [SerializeField]
        private RewardService rewards;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private IGoldWallet injectedWallet;
        private IRunHost injectedHost;
        private IRewards injectedRewards;
        private IShopStockLedger injectedLedger;
        private ISignalBus injectedSignalBus;
        private System.Random random = new();
        private IShopWindow window;
        private ShopVisit visit;
        private IRunHost activeHost;
        private string openShopId;

        public event Action StateChanged;

        public bool IsOpen => this.visit != null;

        public string OpenShopId => this.openShopId;

        public int StockCount => this.visit != null ? this.visit.Stock.Count : 0;

        public int GoldOnHand => this.visit != null ? this.visit.GoldBalance : 0;

        public IReadOnlyList<ShopStockItem> Stock =>
            this.visit != null ? this.visit.Stock : Array.Empty<ShopStockItem>();

        private void OnEnable()
        {
            ShopsAccess.Bind(this);
        }

        private void OnDisable()
        {
            ShopsAccess.Unbind(this);
            this.window = null;
        }

        /// <summary>
        /// Injects visit dependencies for tests and headless callers. Omitted arguments fall back
        /// to the serialized asset wiring and the live Runs wallet and host.
        /// </summary>
        public void Configure(
            ShopStockPool pool,
            IShopStockLedger ledger = null,
            IGoldWallet wallet = null,
            IRunHost host = null,
            IRewards rewardEntry = null,
            ISignalBus bus = null,
            System.Random rng = null)
        {
            this.stockPool = pool;
            this.injectedLedger = ledger;
            this.injectedWallet = wallet;
            this.injectedHost = host;
            this.injectedRewards = rewardEntry;
            this.injectedSignalBus = bus;
            this.random = rng ?? new System.Random();
        }

        public int GetPrice(int index)
        {
            return this.visit != null ? this.visit.GetPrice(index) : 0;
        }

        public bool TryGetStock(int index, out int price, out bool sold)
        {
            price = 0;
            sold = false;
            if (this.visit == null || index < 0 || index >= this.visit.Stock.Count)
            {
                return false;
            }

            var item = this.visit.Stock[index];
            if (item == null)
            {
                return false;
            }

            price = this.visit.GetPrice(index);
            sold = item.IsSold;
            return true;
        }

        public bool OpenShop(string shopId = null)
        {
            if (this.IsOpen)
            {
                return true;
            }

            if (string.IsNullOrEmpty(shopId))
            {
                shopId = "Shop";
            }

            var pool = this.stockPool;
            var wallet = this.ResolveWallet();
            var host = this.ResolveHost();
            var rewardEntry = this.ResolveRewards();
            if (pool == null || wallet == null || host == null || rewardEntry == null)
            {
                Debug.LogWarning("[ShopsService] Missing shop dependency: stockPool, Gold wallet, run host, or Rewards.");
                return false;
            }

            var stock = this.ResolveStock(pool, host, shopId);
            if (stock == null || stock.Count == 0)
            {
                Debug.LogWarning("[ShopsService] Stock pool drew no items.");
                return false;
            }

            this.activeHost = host;
            this.openShopId = shopId;
            this.visit = new ShopVisit(wallet, host, stock, this.RestockSlot);
            this.visit.RestockSoldSlots();
            this.RaiseStateChanged();
            this.window?.ShowShop(shopId);
            return true;
        }

        public bool TryPurchase(int index)
        {
            if (this.visit == null)
            {
                return false;
            }

            var stock = this.visit.Stock;
            if (index < 0 || index >= stock.Count)
            {
                return false;
            }

            var item = stock[index];
            if (item == null || item.IsSold)
            {
                return false;
            }

            var choice = item.Choice;
            if (!this.visit.TryBuy(index))
            {
                this.PublishPurchaseFailed(index);
                this.RaiseStateChanged();
                return false;
            }

            this.ResolveRewards()?.Grant(
                choice,
                this.activeHost,
                RunChoiceSource.Shop,
                this.ResolveSignalBus());
            this.RaiseStateChanged();
            return true;
        }

        public void Leave()
        {
            if (this.visit == null)
            {
                return;
            }

            this.visit = null;
            this.activeHost = null;
            this.openShopId = null;
            this.RaiseStateChanged();
            this.window?.HideShop();
        }

        public void ClearStock()
        {
            this.ResolveLedger()?.Clear();
            this.RaiseStateChanged();
        }

        public void BindWindow(IShopWindow shopWindow)
        {
            this.window = shopWindow;
        }

        public void UnbindWindow(IShopWindow shopWindow)
        {
            if (ReferenceEquals(this.window, shopWindow))
            {
                this.window = null;
            }
        }

        private IReadOnlyList<ShopStockItem> ResolveStock(ShopStockPool pool, IRunHost host, string shopId)
        {
            var ledger = this.ResolveLedger();
            if (ledger != null)
            {
                return ledger.GetOrCreate(shopId, () => pool.Draw(host, this.random));
            }

            return pool.Draw(host, this.random);
        }

        private void RestockSlot(ShopStockItem item)
        {
            if (this.visit == null || this.stockPool == null || this.activeHost == null)
            {
                return;
            }

            this.stockPool.TryRestockSlot(item, this.activeHost, this.random, this.visit.Stock);
        }

        private void PublishPurchaseFailed(int index)
        {
            this.ResolveSignalBus()?.Publish(new ShopPurchaseFailedSignal { Index = index });
        }

        private IGoldWallet ResolveWallet()
        {
            if (this.injectedWallet != null)
            {
                return this.injectedWallet;
            }

            var fromRuns = RunGoldAccess.Wallet;
            if (fromRuns != null)
            {
                return fromRuns;
            }

            var root = this.playerService != null && this.playerService.Player != null
                ? this.playerService.Player.Root
                : null;
            if (root == null)
            {
                return null;
            }

            var behaviour = root.GetComponent<GoldWalletBehaviour>()
                ?? root.GetComponentInChildren<GoldWalletBehaviour>(true);
            if (behaviour != null && RunGoldAccess.Wallet == null)
            {
                RunGoldAccess.Bind(behaviour, behaviour);
            }

            return behaviour;
        }

        private IRunHost ResolveHost()
        {
            if (this.injectedHost != null)
            {
                return this.injectedHost;
            }

            return RunHostAccess.HostFromPlayer(this.playerService != null ? this.playerService.Player : null);
        }

        private IRewards ResolveRewards()
        {
            return this.injectedRewards ?? (IRewards)this.rewards;
        }

        private IShopStockLedger ResolveLedger()
        {
            return this.injectedLedger ?? (IShopStockLedger)this.stockLedger;
        }

        private ISignalBus ResolveSignalBus()
        {
            return this.injectedSignalBus ?? (ISignalBus)this.signalBus;
        }

        private void RaiseStateChanged()
        {
            this.StateChanged?.Invoke();
        }
    }
}
