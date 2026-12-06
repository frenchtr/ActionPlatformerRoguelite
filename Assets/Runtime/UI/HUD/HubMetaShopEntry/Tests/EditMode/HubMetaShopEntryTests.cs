using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HubMetaShopEntry;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.HubMetaShopEntry
{
    public class HubMetaShopEntryTests
    {
        private readonly List<Object> createdObjects = new();

        private ScriptableSignalBus signalBus;
        private MetaCurrencyWallet wallet;
        private MetaProgressionService metaProgression;
        private UIService uiService;
        private TimeClock clock;
        private UIRoot uiRoot;
        private MetaShopScreen metaShopScreen;
        private Button closeShopButton;
        private GameObject entryObject;
        private Button openShopButton;

        [SetUp]
        public void SetUp()
        {
            this.clock = new TimeClock();
            Time.timeScale = 1f;

            this.signalBus = this.Track(ScriptableObject.CreateInstance<ScriptableSignalBus>());
            this.wallet = this.Track(ScriptableObject.CreateInstance<MetaCurrencyWallet>());
            this.metaProgression = this.Track(ScriptableObject.CreateInstance<MetaProgressionService>());
            SetPrivateField(this.metaProgression, "wallet", this.wallet);
            this.uiService = this.Track(ScriptableObject.CreateInstance<UIService>());

            var layers = this.CreateLayers();
            var rootGo = this.Track(new GameObject("UIRoot", typeof(UIRoot)));
            this.uiRoot = rootGo.GetComponent<UIRoot>();
            var controller = new UIController(layers, this.clock);
            SetPrivateField(this.uiRoot, "controller", controller);

            var metaShopGo = this.Track(new GameObject("MetaShop", typeof(RectTransform)));
            metaShopGo.SetActive(false);

            var closeButtonGo = this.Track(new GameObject("CloseButton", typeof(RectTransform), typeof(Button)));
            closeButtonGo.transform.SetParent(metaShopGo.transform, false);
            this.closeShopButton = closeButtonGo.GetComponent<Button>();

            var metaShopView = metaShopGo.AddComponent<MetaShopView>();
            SetPrivateField(metaShopView, "root", metaShopGo);
            SetPrivateField(metaShopView, "closeButton", this.closeShopButton);

            this.metaShopScreen = metaShopGo.AddComponent<MetaShopScreen>();
            SetPrivateField(this.metaShopScreen, "view", metaShopView);
            SetPrivateField(this.metaShopScreen, "metaProgression", this.metaProgression);
            SetPrivateField(this.metaShopScreen, "wallet", this.wallet);
            SetPrivateField(this.metaShopScreen, "uiService", this.uiService);
            SetPrivateField(typeof(UIScreen), this.metaShopScreen, "id", "MetaShop");
            SetPrivateField(typeof(UIScreen), this.metaShopScreen, "pausesGameplay", false);

            SetPrivateField(this.uiRoot, "metaShopScreen", this.metaShopScreen);
            this.uiService.Initialize(this.uiRoot);

            this.entryObject = this.Track(new GameObject("HubMetaShopEntry", typeof(RectTransform)));
            this.entryObject.SetActive(false);

            var buttonGo = this.Track(new GameObject("OpenShopButton", typeof(RectTransform), typeof(Button)));
            buttonGo.transform.SetParent(this.entryObject.transform, false);
            this.openShopButton = buttonGo.GetComponent<Button>();

            var entryView = this.entryObject.AddComponent<HubMetaShopEntryView>();
            SetPrivateField(entryView, "root", this.entryObject);
            SetPrivateField(entryView, "openShopButton", this.openShopButton);

            var entry = this.entryObject.AddComponent<Runtime.UI.HUD.HubMetaShopEntry.HubMetaShopEntry>();
            SetPrivateField(entry, "view", entryView);
            SetPrivateField(entry, "signalBus", this.signalBus);
            SetPrivateField(entry, "wallet", this.wallet);
            SetPrivateField(entry, "uiService", this.uiService);

            this.entryObject.SetActive(true);
            InvokePrivate(entryView, "Awake");
            InvokePrivate(entry, "Awake");
            InvokePrivate(entryView, "OnEnable");
        }

        [TearDown]
        public void TearDown()
        {
            this.clock?.Dispose();
            Time.timeScale = 1f;
            if (this.uiService != null)
            {
                this.uiService.Dispose();
            }

            for (var i = this.createdObjects.Count - 1; i >= 0; i--)
            {
                if (this.createdObjects[i] != null)
                {
                    Object.DestroyImmediate(this.createdObjects[i]);
                }
            }

            this.createdObjects.Clear();
        }

        [Test]
        public void ClickingOpenShopButton_ShowsInitiallyInactiveMetaShopScreen()
        {
            Assert.IsFalse(this.metaShopScreen.gameObject.activeSelf);
            Assert.IsNull(this.uiService.ActiveScreen);

            this.openShopButton.onClick.Invoke();

            Assert.AreSame(this.metaShopScreen, this.uiService.ActiveScreen);
            Assert.IsTrue(this.metaShopScreen.IsVisible);
            Assert.IsTrue(this.metaShopScreen.gameObject.activeSelf);
        }

        [Test]
        public void MetaShopScreenAwake_DoesNotDeactivateActiveScreen()
        {
            this.metaShopScreen.gameObject.SetActive(true);

            InvokePrivate(this.metaShopScreen, "Awake");

            Assert.IsTrue(this.metaShopScreen.gameObject.activeSelf);
        }

        [Test]
        public void ClickingCloseButtonAfterOpening_HidesMetaShopScreen()
        {
            this.openShopButton.onClick.Invoke();
            InvokePrivate(this.metaShopScreen.GetComponent<MetaShopView>(), "OnEnable");
            Assert.AreSame(this.metaShopScreen, this.uiService.ActiveScreen);

            this.closeShopButton.onClick.Invoke();

            Assert.IsNull(this.uiService.ActiveScreen);
            Assert.IsFalse(this.metaShopScreen.IsVisible);
            Assert.IsFalse(this.metaShopScreen.gameObject.activeSelf);
        }

        [Test]
        public void HubChromeUnavailableSignal_HidesActiveMetaShopScreen()
        {
            this.openShopButton.onClick.Invoke();
            Assert.AreSame(this.metaShopScreen, this.uiService.ActiveScreen);

            ISignalBus bus = this.signalBus;
            bus.Publish(new HubChromeAvailabilityChangedSignal { IsAvailable = false });

            Assert.IsNull(this.uiService.ActiveScreen);
            Assert.IsFalse(this.metaShopScreen.IsVisible);
            Assert.IsFalse(this.metaShopScreen.gameObject.activeSelf);
            Assert.IsFalse(this.entryObject.activeSelf);
        }

        [Test]
        public void HubChromeUnavailableSignal_LeavesOtherActiveScreenOpen()
        {
            var otherGo = this.Track(new GameObject("OtherScreen", typeof(RectTransform), typeof(TestScreen)));
            otherGo.SetActive(false);
            var otherScreen = otherGo.GetComponent<TestScreen>();
            otherScreen.Configure("other", pauses: false);

            this.uiService.Show(otherScreen);
            Assert.AreSame(otherScreen, this.uiService.ActiveScreen);

            ISignalBus bus = this.signalBus;
            bus.Publish(new HubChromeAvailabilityChangedSignal { IsAvailable = false });

            Assert.AreSame(otherScreen, this.uiService.ActiveScreen);
            Assert.IsTrue(otherGo.activeSelf);
        }

        private Dictionary<UILayerId, UILayer> CreateLayers()
        {
            var map = new Dictionary<UILayerId, UILayer>();
            foreach (UILayerId id in Enum.GetValues(typeof(UILayerId)))
            {
                var go = this.Track(new GameObject(id.ToString(), typeof(RectTransform), typeof(UILayer)));
                var layer = go.GetComponent<UILayer>();
                layer.Configure(id, null);
                map[id] = layer;
            }

            return map;
        }

        private T Track<T>(T obj)
            where T : Object
        {
            this.createdObjects.Add(obj);
            return obj;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            SetPrivateField(target.GetType(), target, fieldName, value);
        }

        private static void SetPrivateField(Type type, object target, string fieldName, object value)
        {
            type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            target.GetType()
                .GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(target, null);
        }

        private sealed class TestScreen : UIScreen
        {
            public void Configure(string id, bool pauses)
            {
                SetPrivateField(typeof(UIScreen), this, "id", id);
                SetPrivateField(typeof(UIScreen), this, "pausesGameplay", pauses);
            }
        }
    }
}
