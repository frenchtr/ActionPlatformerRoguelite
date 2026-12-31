using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Shop;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.Shop
{
    public class ShopScreenTests
    {
        private UIService service;
        private TimeClock clock;
        private Dictionary<UILayerId, UILayer> layers;
        private UIRoot root;
        private ShopScreen screen;

        [SetUp]
        public void SetUp()
        {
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
    }
}
