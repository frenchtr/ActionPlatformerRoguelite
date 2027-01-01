using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Shops
{
    public class ShopsServiceTests
    {
        private readonly List<UnityEngine.Object> owned = new();

        [SetUp]
        public void SetUp()
        {
            RunGoldAccess.Clear();
            ShopsAccess.Bind(null);
            this.owned.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            RunGoldAccess.Clear();
            ShopsAccess.Bind(null);
            for (var i = this.owned.Count - 1; i >= 0; i--)
            {
                if (this.owned[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(this.owned[i]);
                }
            }

            this.owned.Clear();
        }

        [Test]
        public void Open_ShowsStockAndGold_WithNoUiScreenOrWindow()
        {
            var wallet = new GoldWallet();
            wallet.Add(60);
            var pool = this.CreateStockPool(
                this.CreateOffering("A"),
                this.CreateOffering("B"),
                this.CreateOffering("C"),
                this.CreateOffering("D"));
            var service = this.CreateService(pool, wallet: wallet);
            var changes = 0;
            service.StateChanged += () => changes++;

            Assert.That(service.OpenShop("Shop"), Is.True);

            Assert.That(service.IsOpen, Is.True);
            Assert.That(service.OpenShopId, Is.EqualTo("Shop"));
            Assert.That(service.StockCount, Is.EqualTo(4));
            Assert.That(service.GoldOnHand, Is.EqualTo(60));
            Assert.That(service.Stock.Count, Is.EqualTo(4));
            Assert.That(service.GetPrice(0), Is.EqualTo(25));
            Assert.That(service.TryGetStock(0, out var price, out var sold), Is.True);
            Assert.That(price, Is.EqualTo(25));
            Assert.That(sold, Is.False);
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void TryPurchase_SpendsGold_GrantsShopReward_AndRestocksTheSlot()
        {
            var wallet = new GoldWallet();
            wallet.Add(100);
            var rewards = new FakeRewards();
            var host = new FakeHost();
            var pool = this.CreateStockPool(
                this.CreateOffering("A"),
                this.CreateOffering("B"),
                this.CreateOffering("C"),
                this.CreateOffering("D"),
                this.CreateOffering("E"),
                this.CreateOffering("F"));
            var service = this.CreateService(pool, wallet: wallet, host: host, rewards: rewards);
            var changes = 0;
            service.StateChanged += () => changes++;

            Assert.That(service.OpenShop("Shop"), Is.True);
            var bought = service.Stock[0].Choice.DisplayName;
            var price = service.GetPrice(0);
            var kept = new[]
            {
                service.Stock[1].Choice.DisplayName,
                service.Stock[2].Choice.DisplayName,
                service.Stock[3].Choice.DisplayName,
            };

            Assert.That(service.TryPurchase(0), Is.True);

            Assert.That(wallet.Balance, Is.EqualTo(100 - price));
            Assert.That(rewards.Grants.Count, Is.EqualTo(1));
            Assert.That(rewards.Grants[0].Choice.DisplayName, Is.EqualTo(bought));
            Assert.That(rewards.Grants[0].Source, Is.EqualTo(RunChoiceSource.Shop));
            Assert.That(rewards.Grants[0].Host, Is.SameAs(host));
            Assert.That(service.Stock[0].IsSold, Is.False);
            Assert.That(service.Stock[0].Choice.DisplayName, Is.Not.EqualTo(bought));
            Assert.That(service.Stock[0].Choice.DisplayName, Is.Not.EqualTo(kept[0]));
            Assert.That(service.Stock[0].Choice.DisplayName, Is.Not.EqualTo(kept[1]));
            Assert.That(service.Stock[0].Choice.DisplayName, Is.Not.EqualTo(kept[2]));
            Assert.That(service.Stock[1].Choice.DisplayName, Is.EqualTo(kept[0]));
            Assert.That(service.Stock[2].Choice.DisplayName, Is.EqualTo(kept[1]));
            Assert.That(service.Stock[3].Choice.DisplayName, Is.EqualTo(kept[2]));
            Assert.That(changes, Is.EqualTo(2));
        }

        [Test]
        public void TryPurchase_WithOneRestockCharge_SecondPurchaseStaysSold()
        {
            var wallet = new GoldWallet();
            wallet.Add(100);
            var pool = this.CreateStockPoolWithRestocks(
                1,
                this.CreateOffering("A"),
                this.CreateOffering("B"),
                this.CreateOffering("C"),
                this.CreateOffering("D"),
                this.CreateOffering("E"),
                this.CreateOffering("F"));
            var service = this.CreateService(pool, wallet: wallet);

            Assert.That(service.OpenShop("Shop"), Is.True);
            Assert.That(service.TryPurchase(0), Is.True);
            var replacement = service.Stock[0].Choice.DisplayName;
            var replacementPrice = service.GetPrice(0);
            var goldAfterFirst = wallet.Balance;

            Assert.That(service.TryPurchase(0), Is.True);

            Assert.That(wallet.Balance, Is.EqualTo(goldAfterFirst - replacementPrice));
            Assert.That(service.Stock[0].IsSold, Is.True);
            Assert.That(service.Stock[0].Choice.DisplayName, Is.EqualTo(replacement));
        }

        [Test]
        public void TryPurchase_WithNoRestockCharges_MarksSold()
        {
            var wallet = new GoldWallet();
            wallet.Add(100);
            var pool = this.CreateStockPoolWithRestocks(
                0,
                this.CreateOffering("A"),
                this.CreateOffering("B"),
                this.CreateOffering("C"),
                this.CreateOffering("D"));
            var service = this.CreateService(pool, wallet: wallet);

            Assert.That(service.OpenShop("Shop"), Is.True);
            Assert.That(service.TryPurchase(0), Is.True);

            Assert.That(service.Stock[0].IsSold, Is.True);
        }

        [Test]
        public void TryPurchase_WhenUnaffordable_PublishesFailure_AndDoesNotGrantOrRestock()
        {
            var wallet = new GoldWallet();
            var bus = new SignalBus();
            var failureIndex = -1;
            ISignalBus listener = bus;
            listener.Subscribe<ShopPurchaseFailedSignal>(signal => failureIndex = signal.Index);
            var rewards = new FakeRewards();
            var pool = this.CreateStockPool(
                this.CreateOffering("A"),
                this.CreateOffering("B"),
                this.CreateOffering("C"),
                this.CreateOffering("D"));
            var service = this.CreateService(pool, wallet: wallet, rewards: rewards, bus: bus);

            Assert.That(service.OpenShop("Shop"), Is.True);
            var title = service.Stock[0].Choice.DisplayName;

            Assert.That(service.TryPurchase(0), Is.False);

            Assert.That(wallet.Balance, Is.EqualTo(0));
            Assert.That(service.Stock[0].IsSold, Is.False);
            Assert.That(service.Stock[0].Choice.DisplayName, Is.EqualTo(title));
            Assert.That(rewards.Grants.Count, Is.EqualTo(0));
            Assert.That(failureIndex, Is.EqualTo(0));
        }

        [Test]
        public void TryPurchase_WhenClosed_ReturnsFalse_AndPublishesNothing()
        {
            var bus = new SignalBus();
            var failures = 0;
            ISignalBus listener = bus;
            listener.Subscribe<ShopPurchaseFailedSignal>(_ => failures++);
            var pool = this.CreateStockPool(
                this.CreateOffering("A"),
                this.CreateOffering("B"),
                this.CreateOffering("C"),
                this.CreateOffering("D"));
            var service = this.CreateService(pool, wallet: new GoldWallet(), bus: bus);

            Assert.That(service.TryPurchase(0), Is.False);
            Assert.That(failures, Is.EqualTo(0));
        }

        [Test]
        public void Leave_ClosesWithoutSpending()
        {
            var wallet = new GoldWallet();
            wallet.Add(60);
            var pool = this.CreateStockPool(
                this.CreateOffering("A"),
                this.CreateOffering("B"),
                this.CreateOffering("C"),
                this.CreateOffering("D"));
            var service = this.CreateService(pool, wallet: wallet);
            Assert.That(service.OpenShop("Shop"), Is.True);

            service.Leave();

            Assert.That(service.IsOpen, Is.False);
            Assert.That(service.OpenShopId, Is.Null);
            Assert.That(service.StockCount, Is.EqualTo(0));
            Assert.That(wallet.Balance, Is.EqualTo(60));
        }

        [Test]
        public void Window_IsToldToShowOnOpen_AndHideOnLeave()
        {
            var wallet = new GoldWallet();
            wallet.Add(60);
            var window = new FakeWindow();
            var pool = this.CreateStockPool(
                this.CreateOffering("A"),
                this.CreateOffering("B"),
                this.CreateOffering("C"),
                this.CreateOffering("D"));
            var service = this.CreateService(pool, wallet: wallet);
            service.BindWindow(window);

            Assert.That(service.OpenShop("Shop_A"), Is.True);
            Assert.That(window.ShowCount, Is.EqualTo(1));
            Assert.That(window.LastShowId, Is.EqualTo("Shop_A"));

            service.Leave();

            Assert.That(window.HideCount, Is.EqualTo(1));
        }

        [Test]
        public void ReopenSameShop_KeepsRestockedSlot_DoesNotRedrawShelf()
        {
            var wallet = new GoldWallet();
            wallet.Add(200);
            var ledger = this.CreateLedger();
            var pool = this.CreateStockPool(
                this.CreateOffering("A"),
                this.CreateOffering("B"),
                this.CreateOffering("C"),
                this.CreateOffering("D"),
                this.CreateOffering("E"),
                this.CreateOffering("F"));
            var host = new FakeHost();

            var first = this.CreateService(pool, ledger: ledger, wallet: wallet, host: host, rng: 1);
            Assert.That(first.OpenShop("Shop_A"), Is.True);
            Assert.That(first.TryPurchase(0), Is.True);
            var restocked = new[]
            {
                first.Stock[0].Choice.DisplayName,
                first.Stock[1].Choice.DisplayName,
                first.Stock[2].Choice.DisplayName,
                first.Stock[3].Choice.DisplayName,
            };
            first.Leave();
            UnityEngine.Object.DestroyImmediate(first);

            var second = this.CreateService(pool, ledger: ledger, wallet: wallet, host: host, rng: 99);
            Assert.That(second.OpenShop("Shop_A"), Is.True);

            Assert.That(second.Stock[0].IsSold, Is.False);
            Assert.That(second.Stock[0].Choice.DisplayName, Is.EqualTo(restocked[0]));
            Assert.That(second.Stock[1].Choice.DisplayName, Is.EqualTo(restocked[1]));
            Assert.That(second.Stock[2].Choice.DisplayName, Is.EqualTo(restocked[2]));
            Assert.That(second.Stock[3].Choice.DisplayName, Is.EqualTo(restocked[3]));
        }

        [Test]
        public void DifferentShopIds_KeepIndependentStock()
        {
            var wallet = new GoldWallet();
            wallet.Add(500);
            var ledger = this.CreateLedger();
            var pool = this.CreateStockPool(
                this.CreateOffering("A"),
                this.CreateOffering("B"),
                this.CreateOffering("C"),
                this.CreateOffering("D"));
            var host = new FakeHost();
            var service = this.CreateService(pool, ledger: ledger, wallet: wallet, host: host, rng: 1);

            Assert.That(service.OpenShop("Shop_A"), Is.True);
            Assert.That(service.TryPurchase(0), Is.True);
            var shopATitles = new[]
            {
                service.Stock[0].Choice.DisplayName,
                service.Stock[1].Choice.DisplayName,
                service.Stock[2].Choice.DisplayName,
                service.Stock[3].Choice.DisplayName,
            };
            service.Leave();

            Assert.That(service.OpenShop("Shop_B"), Is.True);
            Assert.That(service.Stock[0].IsSold, Is.False);
            service.Leave();

            Assert.That(service.OpenShop("Shop_A"), Is.True);
            Assert.That(service.Stock[0].IsSold, Is.False);
            Assert.That(service.Stock[0].Choice.DisplayName, Is.EqualTo(shopATitles[0]));
            Assert.That(service.Stock[1].Choice.DisplayName, Is.EqualTo(shopATitles[1]));
            Assert.That(service.Stock[2].Choice.DisplayName, Is.EqualTo(shopATitles[2]));
            Assert.That(service.Stock[3].Choice.DisplayName, Is.EqualTo(shopATitles[3]));
        }

        [Test]
        public void ClearStock_ClearsTheLedger()
        {
            var ledger = this.CreateLedger();
            var pool = this.CreateStockPool(
                this.CreateOffering("A"),
                this.CreateOffering("B"),
                this.CreateOffering("C"),
                this.CreateOffering("D"));
            var service = this.CreateService(pool, ledger: ledger, wallet: new GoldWallet());
            Assert.That(service.OpenShop("Shop_A"), Is.True);
            Assert.That(ledger.ListShopIds(), Is.Not.Empty);

            service.ClearStock();

            Assert.That(ledger.ListShopIds(), Is.Empty);
        }

        [Test]
        public void Open_WithEmptyStock_FailsAndStaysClosed()
        {
            var pool = this.CreateStockPool();
            var service = this.CreateService(pool, wallet: new GoldWallet());

            Assert.That(service.OpenShop("Shop"), Is.False);
            Assert.That(service.IsOpen, Is.False);
        }

        [Test]
        public void Open_WithRunsGoldBound_UsesTheRunsWallet()
        {
            var hostGo = new GameObject("RunsGold");
            this.owned.Add(hostGo);
            hostGo.SetActive(false);
            var wallet = hostGo.AddComponent<GoldWalletBehaviour>();
            hostGo.SetActive(true);
            wallet.Add(40);
            RunGoldAccess.Bind(wallet, wallet);
            var pool = this.CreateStockPool(
                this.CreateOffering("A"),
                this.CreateOffering("B"),
                this.CreateOffering("C"),
                this.CreateOffering("D"));
            var service = this.CreateService(pool, wallet: null, host: new FakeHost());

            Assert.That(service.OpenShop("Shop"), Is.True);
            Assert.That(service.GoldOnHand, Is.EqualTo(40));
        }

        [Test]
        public void Open_BindsRunsGoldFromPlayerBody_WhenStaticWalletIsUnbound()
        {
            var playerService = ScriptableObject.CreateInstance<ScriptablePlayerService>();
            this.owned.Add(playerService);
            var player = new GameObject("Player");
            this.owned.Add(player);
            player.SetActive(false);
            player.AddComponent<HealthBehaviour>();
            player.AddComponent<RunHostBehaviour>();
            var wallet = player.AddComponent<GoldWalletBehaviour>();
            var body = player.AddComponent<PlayerCharacter>();
            SetField(body, "playerService", playerService);
            player.SetActive(true);
            wallet.Add(15);
            playerService.Bind(body);
            RunGoldAccess.Clear();
            var pool = this.CreateStockPool(
                this.CreateOffering("A"),
                this.CreateOffering("B"),
                this.CreateOffering("C"),
                this.CreateOffering("D"));
            var service = this.CreateService(pool, wallet: null, host: null);
            SetField(service, "playerService", playerService);

            Assert.That(service.OpenShop("Shop"), Is.True);
            Assert.That(service.GoldOnHand, Is.EqualTo(15));
            Assert.That(RunGoldAccess.Wallet, Is.SameAs(wallet));
        }

        [Test]
        public void Asset_IsWiredToStockPoolLedgerRewardsPlayerServiceAndBus()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ShopsService>(
                "Assets/Runtime/Content/Shops/Shops Service.asset");
            Assert.That(asset, Is.Not.Null);
            var serialized = new SerializedObject(asset);
            Assert.That(serialized.FindProperty("stockPool").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("stockLedger").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("rewards").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("playerService").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("signalBus").objectReferenceValue, Is.Not.Null);
            ShopsAccess.Unbind(asset);
        }

        private ShopsService CreateService(
            ShopStockPool pool,
            IShopStockLedger ledger = null,
            IGoldWallet wallet = null,
            IRunHost host = null,
            IRewards rewards = null,
            ISignalBus bus = null,
            int? rng = null)
        {
            var service = ScriptableObject.CreateInstance<ShopsService>();
            this.owned.Add(service);
            service.Configure(
                pool,
                ledger,
                wallet,
                host ?? new FakeHost(),
                rewards ?? new FakeRewards(),
                bus,
                rng.HasValue ? new System.Random(rng.Value) : new System.Random(1));
            return service;
        }

        private ShopStockLedger CreateLedger()
        {
            var ledger = ScriptableObject.CreateInstance<ShopStockLedger>();
            this.owned.Add(ledger);
            return ledger;
        }

        private ShopStockPool CreateStockPool(params ScriptableObject[] offerings)
        {
            return this.CreateStockPoolWithRestocks(ShopStockItem.UnlimitedRestocks, offerings);
        }

        private ShopStockPool CreateStockPoolWithRestocks(int restocksPerSlot, params ScriptableObject[] offerings)
        {
            var provider = ScriptableObject.CreateInstance<OfferingPool>();
            this.owned.Add(provider);
            SetField(provider, "offerings", offerings);
            var source = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            this.owned.Add(source);
            SetField(source, "providers", new ScriptableObject[] { provider });
            var prices = ScriptableObject.CreateInstance<ShopPriceTable>();
            this.owned.Add(prices);
            SetField(prices, "defaultPrice", 25);
            var pool = ScriptableObject.CreateInstance<ShopStockPool>();
            this.owned.Add(pool);
            SetField(pool, "sourcePool", source);
            SetField(pool, "priceTable", prices);
            SetField(pool, "stockCount", 4);
            SetField(pool, "restocksPerSlot", restocksPerSlot);
            return pool;
        }

        private HealOffering CreateOffering(string displayName)
        {
            var offering = ScriptableObject.CreateInstance<HealOffering>();
            this.owned.Add(offering);
            offering.name = displayName;
            SetField(offering, "displayName", displayName);
            SetField(offering, "description", $"{displayName} description");
            SetField(offering, "effectType", OfferingEffectType.Heal);
            SetField(offering, "amount", 10f);
            return offering;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Missing field '{fieldName}' on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private sealed class FakeWindow : IShopWindow
        {
            public int ShowCount { get; private set; }

            public int HideCount { get; private set; }

            public string LastShowId { get; private set; }

            public bool ShowShop(string shopId)
            {
                this.ShowCount++;
                this.LastShowId = shopId;
                return true;
            }

            public void HideShop()
            {
                this.HideCount++;
            }
        }

        private sealed class FakeRewards : IRewards
        {
            public readonly List<(OfferingChoice Choice, IRunHost Host, RunChoiceSource Source)> Grants = new();

            public void BindPool(CompositeOfferingPool pool)
            {
            }

            public void ClearPool(CompositeOfferingPool pool)
            {
            }

            public bool Grant(
                OfferingChoice choice,
                IRunHost host,
                RunChoiceSource source,
                ISignalBus signalBus = null)
            {
                this.Grants.Add((choice, host, source));
                return true;
            }

            public bool Grant(
                IBoon boon,
                IRunHost host,
                RunChoiceSource source,
                ISignalBus signalBus = null)
            {
                return true;
            }

            public bool Grant(HealOffering heal, IRunHost host)
            {
                return true;
            }
        }

        private sealed class FakeHost : IRunHost
        {
            public bool TryGet<T>(out T service) where T : class
            {
                if (typeof(T) == typeof(IHasHealth))
                {
                    service = new FakeHasHealth() as T;
                    return service != null;
                }

                service = null;
                return false;
            }
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; } = null;
        }
    }
}
