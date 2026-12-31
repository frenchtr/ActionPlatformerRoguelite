using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops.ShopMenu;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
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
        private readonly List<Object> owned = new();

        [SetUp]
        public void SetUp()
        {
            RunGoldAccess.Clear();
            this.owned.Clear();
            this.service = ScriptableObject.CreateInstance<UIService>();
            this.clock = new TimeClock();
            this.layers = new Dictionary<UILayerId, UILayer>();
            foreach (UILayerId id in System.Enum.GetValues(typeof(UILayerId)))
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
            typeof(ShopScreen)
                .GetField("uiService", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(this.screen, this.service);
        }

        [TearDown]
        public void TearDown()
        {
            RunGoldAccess.Clear();
            this.clock.Dispose();
            Time.timeScale = 1f;
            Object.DestroyImmediate(this.screen.gameObject);
            Object.DestroyImmediate(this.root.gameObject);
            foreach (var layer in this.layers.Values)
            {
                Object.DestroyImmediate(layer.gameObject);
            }

            this.service.Dispose();
            Object.DestroyImmediate(this.service);
            for (var i = 0; i < this.owned.Count; i++)
            {
                if (this.owned[i] != null)
                {
                    Object.DestroyImmediate(this.owned[i]);
                }
            }

            this.owned.Clear();
        }

        [Test]
        public void Shown_WithoutResolvableDependencies_LogsErrorAndClosesOverlay()
        {
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(@"\[ShopScreen\] Cannot open shop"));

            this.service.PushOverlay(this.screen);

            Assert.AreEqual(0, this.service.OverlayCount);
            Assert.IsFalse(this.screen.gameObject.activeSelf);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void PushShop_WhenShopSelfCloses_ReturnsFalse()
        {
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(@"\[ShopScreen\] Cannot open shop"));

            typeof(UIRoot)
                .GetField("shopScreen", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(this.root, this.screen);

            Assert.IsFalse(this.service.PushShop("Shop"));
            Assert.AreEqual(0, this.service.OverlayCount);
            Assert.IsFalse(this.screen.IsShowingShop);
        }

        [Test]
        public void Shown_WithRunsGoldAndNoOldWallet_OpensShop()
        {
            var wallet = this.CreateBoundRunsWallet(startingGold: 40);
            this.WireShopScreen(walletHost: null, playerService: null);

            this.service.PushOverlay(this.screen);

            Assert.IsTrue(this.screen.IsShowingShop);
            Assert.AreEqual(1, this.service.OverlayCount);
            Assert.AreEqual(40, this.screen.OpenGold);
            Assert.AreSame(wallet, RunGoldAccess.Wallet);
            Assert.IsNull(GetField(this.screen, "runMetaBootstrap"));
        }

        [Test]
        public void Shown_BindsRunsGoldFromPlayerBody_WhenStaticWalletIsUnbound()
        {
            var player = this.CreatePlayerBody(startingGold: 15, out var wallet, out var playerService);
            RunGoldAccess.Clear();
            this.WireShopScreen(walletHost: player.GetComponent<RunHostBehaviour>(), playerService: playerService);

            this.service.PushOverlay(this.screen);

            Assert.IsTrue(this.screen.IsShowingShop);
            Assert.AreEqual(15, this.screen.OpenGold);
            Assert.AreSame(wallet, RunGoldAccess.Wallet);
            Assert.IsNull(GetField(this.screen, "runMetaBootstrap"));
        }

        private GoldWalletBehaviour CreateBoundRunsWallet(int startingGold)
        {
            var host = new GameObject("RunsGold");
            this.owned.Add(host);
            host.SetActive(false);
            var wallet = host.AddComponent<GoldWalletBehaviour>();
            host.SetActive(true);
            wallet.Add(startingGold);
            RunGoldAccess.Bind(wallet, wallet);
            return wallet;
        }

        private GameObject CreatePlayerBody(
            int startingGold,
            out GoldWalletBehaviour wallet,
            out ScriptablePlayerService playerService)
        {
            playerService = ScriptableObject.CreateInstance<ScriptablePlayerService>();
            this.owned.Add(playerService);

            var player = new GameObject("Player");
            this.owned.Add(player);
            player.SetActive(false);
            player.AddComponent<HealthBehaviour>();
            player.AddComponent<RunHostBehaviour>();
            wallet = player.AddComponent<GoldWalletBehaviour>();
            var body = player.AddComponent<PlayerCharacter>();
            SetField(body, "playerService", playerService);
            player.SetActive(true);
            wallet.Add(startingGold);
            playerService.Bind(body);
            return player;
        }

        private void WireShopScreen(RunHostBehaviour walletHost, ScriptablePlayerService playerService)
        {
            var view = this.screen.gameObject.AddComponent<ShopMenuView>();
            var host = walletHost;
            if (host == null)
            {
                var hostGo = new GameObject("ShopHost");
                this.owned.Add(hostGo);
                hostGo.AddComponent<HealthBehaviour>();
                host = hostGo.AddComponent<RunHostBehaviour>();
            }

            var stockPool = CreateStockPool(
                CreateOffering("A"),
                CreateOffering("B"),
                CreateOffering("C"),
                CreateOffering("D"));
            var rewards = ScriptableObject.CreateInstance<RewardService>();
            this.owned.Add(rewards);

            SetField(this.screen, "view", view);
            SetField(this.screen, "stockPool", stockPool);
            SetField(this.screen, "recipientHost", host);
            SetField(this.screen, "rewardService", rewards);
            SetField(this.screen, "playerService", playerService);
            SetField(this.screen, "runMetaBootstrap", null);
        }

        private ShopStockPool CreateStockPool(params ScriptableObject[] offerings)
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

        private static object GetField(object target, string fieldName)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Missing field '{fieldName}'");
            return field.GetValue(target);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Missing field '{fieldName}'");
            field.SetValue(target, value);
        }
    }
}
