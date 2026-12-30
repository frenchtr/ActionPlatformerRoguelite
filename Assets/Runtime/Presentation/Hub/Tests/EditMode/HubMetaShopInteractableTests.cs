using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Hub;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Hub;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.MetaShop;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Hub
{
    public class HubMetaShopInteractableTests
    {
        private readonly List<Object> createdObjects = new();

        private ScriptableSignalBus signalBus;
        private MetaCurrencyWallet wallet;
        private MetaProgressionService metaProgression;
        private UIService uiService;
        private TimeClock clock;
        private UIRoot uiRoot;
        private MetaShopScreen metaShopScreen;
        private HubMetaShopInteractable interactable;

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

            var metaShopView = metaShopGo.AddComponent<MetaShopView>();
            SetPrivateField(metaShopView, "root", metaShopGo);
            SetPrivateField(metaShopView, "closeButton", closeButtonGo.GetComponent<Button>());

            this.metaShopScreen = metaShopGo.AddComponent<MetaShopScreen>();
            SetPrivateField(this.metaShopScreen, "view", metaShopView);
            SetPrivateField(this.metaShopScreen, "metaProgression", this.metaProgression);
            SetPrivateField(this.metaShopScreen, "wallet", this.wallet);
            SetPrivateField(this.metaShopScreen, "uiService", this.uiService);
            SetPrivateField(typeof(UIScreen), this.metaShopScreen, "id", "MetaShop");
            SetPrivateField(typeof(UIScreen), this.metaShopScreen, "pausesGameplay", false);

            SetPrivateField(this.uiRoot, "metaShopScreen", this.metaShopScreen);
            this.uiService.Initialize(this.uiRoot);

            var counterGo = this.Track(new GameObject("MetaShopCounter", typeof(BoxCollider), typeof(HubMetaShopInteractable)));
            counterGo.GetComponent<BoxCollider>().isTrigger = true;
            this.interactable = counterGo.GetComponent<HubMetaShopInteractable>();
            SetPrivateField(this.interactable, "signalBus", this.signalBus);
            SetPrivateField(this.interactable, "uiService", this.uiService);

            counterGo.SetActive(false);
            counterGo.SetActive(true);
            InvokePrivate(this.interactable, "OnEnable");
        }

        [TearDown]
        public void TearDown()
        {
            this.clock?.Dispose();
            Time.timeScale = 1f;
            this.uiService?.Dispose();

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
        public void HubPrefab_ContainsMetaShopInteractable()
        {
            var hub = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Content/Hub/Hub.prefab");
            Assert.That(hub, Is.Not.Null);
            Assert.That(
                hub.GetComponentInChildren<HubMetaShopInteractable>(true),
                Is.Not.Null,
                "Hub.prefab must include HubMetaShopInteractable.");
        }

        [Test]
        public void TryOpenMetaShop_ShowsMetaShopScreen()
        {
            Assert.IsNull(this.uiService.ActiveScreen);

            InvokePrivate(this.interactable, "TryOpenMetaShop");

            Assert.AreSame(this.metaShopScreen, this.uiService.ActiveScreen);
            Assert.IsTrue(this.metaShopScreen.IsVisible);
        }

        [Test]
        public void HubChromeUnavailable_HidesActiveMetaShop()
        {
            InvokePrivate(this.interactable, "TryOpenMetaShop");
            Assert.AreSame(this.metaShopScreen, this.uiService.ActiveScreen);

            ISignalBus bus = this.signalBus;
            bus.Publish(new HubChromeAvailabilityChangedSignal { IsAvailable = false });

            Assert.IsNull(this.uiService.ActiveScreen);
            Assert.IsFalse(this.metaShopScreen.IsVisible);
        }

        [Test]
        public void HubChromeUnavailable_LeavesOtherActiveScreenOpen()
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
