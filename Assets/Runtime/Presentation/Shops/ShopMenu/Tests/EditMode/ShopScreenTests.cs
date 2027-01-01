using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops.ShopMenu;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Shops.ShopMenu
{
    public class ShopScreenTests
    {
        private UIService service;
        private TimeClock clock;
        private Dictionary<UILayerId, UILayer> layers;
        private UIRoot root;
        private ShopScreen screen;
        private readonly List<UnityEngine.Object> owned = new();

        [SetUp]
        public void SetUp()
        {
            RunGoldAccess.Clear();
            ShopsAccess.Bind(null);
            this.owned.Clear();
            this.service = ScriptableObject.CreateInstance<UIService>();
            this.clock = new TimeClock();
            this.layers = new Dictionary<UILayerId, UILayer>();
            foreach (UILayerId id in Enum.GetValues(typeof(UILayerId)))
            {
                var go = new GameObject(id.ToString(), typeof(RectTransform), typeof(UILayer));
                var layer = go.GetComponent<UILayer>();
                layer.Configure(id, null);
                this.layers[id] = layer;
            }

            this.root = new GameObject("UIRoot", typeof(UIRoot)).GetComponent<UIRoot>();
            typeof(UIRoot)
                .GetField("controller", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(this.root, new UIController(this.layers, this.clock));
            this.service.Initialize(this.root);

            var screenGo = new GameObject("ShopMenu", typeof(RectTransform));
            screenGo.SetActive(false);
            this.screen = screenGo.AddComponent<ShopScreen>();
            typeof(UIScreen)
                .GetField("pausesGameplay", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(this.screen, true);
            SetField(this.screen, "uiService", this.service);
        }

        [TearDown]
        public void TearDown()
        {
            RunGoldAccess.Clear();
            ShopsAccess.Bind(null);
            this.clock.Dispose();
            Time.timeScale = 1f;
            UnityEngine.Object.DestroyImmediate(this.screen.gameObject);
            UnityEngine.Object.DestroyImmediate(this.root.gameObject);
            foreach (var layer in this.layers.Values)
            {
                UnityEngine.Object.DestroyImmediate(layer.gameObject);
            }

            this.service.Dispose();
            UnityEngine.Object.DestroyImmediate(this.service);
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
        public void Shown_WithoutBoundShops_LogsErrorAndClosesOverlay()
        {
            LogAssert.Expect(
                LogType.Error,
                new System.Text.RegularExpressions.Regex(@"\[ShopScreen\] Cannot open shop"));

            this.service.PushOverlay(this.screen);

            Assert.AreEqual(0, this.service.OverlayCount);
            Assert.IsFalse(this.screen.gameObject.activeSelf);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void PushShop_WhenShopSelfCloses_ReturnsFalse()
        {
            LogAssert.Expect(
                LogType.Error,
                new System.Text.RegularExpressions.Regex(@"\[ShopScreen\] Cannot open shop"));

            SetField(this.root, "shopScreen", this.screen);

            Assert.IsFalse(this.service.PushShop("Shop"));
            Assert.AreEqual(0, this.service.OverlayCount);
            Assert.IsFalse(this.screen.IsShowingShop);
        }

        [Test]
        public void Shown_WithOpenVisit_RendersStockAndGold()
        {
            var shops = this.CreateOpenShop(startingGold: 40);
            this.WireShopScreen(shops);

            this.service.PushOverlay(this.screen);

            Assert.IsTrue(this.screen.IsShowingShop);
            Assert.AreEqual(1, this.service.OverlayCount);
            Assert.AreEqual(40, this.screen.OpenGold);
            Assert.AreEqual(4, this.screen.OpenStockCount);
            Assert.AreEqual("Shop", this.screen.OpenShopId);
            Assert.IsTrue(this.screen.TryGetOpenStock(0, out var price, out var sold));
            Assert.AreEqual(25, price);
            Assert.IsFalse(sold);
        }

        [Test]
        public void TryBuyItem_ForwardsToShops_AndRefreshesThePassiveView()
        {
            var shops = this.CreateOpenShop(startingGold: 100);
            this.WireShopScreen(shops);
            this.service.PushOverlay(this.screen);

            Assert.IsTrue(this.screen.TryBuyItem(0));

            Assert.IsTrue(this.screen.IsShowingShop);
            Assert.AreEqual(75, this.screen.OpenGold);
            Assert.AreEqual(75, shops.GoldOnHand);
            Assert.IsTrue(this.screen.TryGetOpenStock(0, out _, out var sold));
            Assert.IsFalse(sold);
        }

        [Test]
        public void CloseOpenShop_ClosesTheVisitAndOverlay()
        {
            var shops = this.CreateOpenShop(startingGold: 40);
            this.WireShopScreen(shops);
            this.service.PushOverlay(this.screen);

            this.screen.CloseOpenShop();

            Assert.IsFalse(shops.IsOpen);
            Assert.AreEqual(0, this.service.OverlayCount);
            Assert.IsFalse(this.screen.IsShowingShop);
        }

        [Test]
        public void LeavingFromAnotherCaller_ClosesTheScreen()
        {
            var shops = this.CreateOpenShop(startingGold: 40);
            this.WireShopScreen(shops);
            this.service.PushOverlay(this.screen);

            shops.Leave();

            Assert.AreEqual(0, this.service.OverlayCount);
            Assert.IsFalse(this.screen.IsShowingShop);
        }

        [Test]
        public void OpenShop_ThroughBoundUiRoot_ShowsAndHidesThePassiveScreen()
        {
            var shops = this.CreateShop(startingGold: 40);
            ShopsAccess.Bind(shops);
            shops.BindWindow(this.root);
            SetField(this.root, "shopScreen", this.screen);
            this.WireShopScreen(shops, bindShops: false);

            Assert.IsTrue(shops.OpenShop("Shop"));
            Assert.AreEqual(1, this.service.OverlayCount);
            Assert.IsTrue(this.screen.IsShowingShop);
            Assert.AreEqual(40, this.screen.OpenGold);

            shops.Leave();

            Assert.IsFalse(shops.IsOpen);
            Assert.AreEqual(0, this.service.OverlayCount);
            Assert.IsFalse(this.screen.IsShowingShop);
        }

        private ShopsService CreateOpenShop(int startingGold)
        {
            var shops = this.CreateShop(startingGold);
            Assert.IsTrue(shops.OpenShop("Shop"));
            return shops;
        }

        private ShopsService CreateShop(int startingGold)
        {
            var wallet = new GoldWallet();
            wallet.Add(startingGold);
            var pool = CreateStockPool();
            var shops = ScriptableObject.CreateInstance<ShopsService>();
            this.owned.Add(shops);
            shops.Configure(
                pool,
                wallet: wallet,
                host: new FakeHost(),
                rewardEntry: new FakeRewards(),
                rng: new System.Random(1));
            return shops;
        }

        private void WireShopScreen(ShopsService shops, bool bindShops = true)
        {
            var view = this.screen.gameObject.AddComponent<ShopMenuView>();
            SetField(this.screen, "view", view);
            SetField(this.screen, "shopsService", shops);
            if (bindShops)
            {
                ShopsAccess.Bind(shops);
            }
        }

        private ShopStockPool CreateStockPool()
        {
            var provider = ScriptableObject.CreateInstance<OfferingPool>();
            this.owned.Add(provider);
            SetField(
                provider,
                "offerings",
                new ScriptableObject[]
                {
                    CreateOffering("A"),
                    CreateOffering("B"),
                    CreateOffering("C"),
                    CreateOffering("D"),
                    CreateOffering("E"),
                    CreateOffering("F"),
                });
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
            SetField(pool, "restocksPerSlot", ShopStockItem.UnlimitedRestocks);
            return pool;
        }

        private HealOffering CreateOffering(string displayName)
        {
            var offering = ScriptableObject.CreateInstance<HealOffering>();
            this.owned.Add(offering);
            offering.name = displayName;
            SetField(offering, "displayName", displayName);
            SetField(offering, "description", displayName);
            SetField(offering, "effectType", OfferingEffectType.Heal);
            SetField(offering, "amount", 10f);
            return offering;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Missing field '{fieldName}'");
            field.SetValue(target, value);
        }

        private sealed class FakeRewards : IRewards
        {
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
