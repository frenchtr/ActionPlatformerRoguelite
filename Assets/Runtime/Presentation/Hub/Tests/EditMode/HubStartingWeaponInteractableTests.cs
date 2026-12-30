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
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.StartingWeapon;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Hub
{
    public class HubStartingWeaponInteractableTests
    {
        private readonly List<Object> createdObjects = new();

        private ScriptableSignalBus signalBus;
        private MetaProgressionService metaProgression;
        private UIService uiService;
        private TimeClock clock;
        private UIRoot uiRoot;
        private StartingWeaponScreen startingWeaponScreen;
        private HubStartingWeaponInteractable interactable;

        [SetUp]
        public void SetUp()
        {
            this.clock = new TimeClock();
            Time.timeScale = 1f;

            this.signalBus = this.Track(ScriptableObject.CreateInstance<ScriptableSignalBus>());
            this.metaProgression = this.Track(ScriptableObject.CreateInstance<MetaProgressionService>());
            this.uiService = this.Track(ScriptableObject.CreateInstance<UIService>());

            var layers = this.CreateLayers();
            var rootGo = this.Track(new GameObject("UIRoot", typeof(UIRoot)));
            this.uiRoot = rootGo.GetComponent<UIRoot>();
            var controller = new UIController(layers, this.clock);
            SetPrivateField(this.uiRoot, "controller", controller);

            var screenGo = this.Track(new GameObject("StartingWeapon", typeof(RectTransform)));
            screenGo.SetActive(false);

            var closeButtonGo = this.Track(new GameObject("CloseButton", typeof(RectTransform), typeof(Button)));
            closeButtonGo.transform.SetParent(screenGo.transform, false);

            var view = screenGo.AddComponent<StartingWeaponView>();
            SetPrivateField(view, "root", screenGo);
            SetPrivateField(view, "closeButton", closeButtonGo.GetComponent<Button>());

            this.startingWeaponScreen = screenGo.AddComponent<StartingWeaponScreen>();
            SetPrivateField(this.startingWeaponScreen, "view", view);
            SetPrivateField(this.startingWeaponScreen, "metaProgression", this.metaProgression);
            SetPrivateField(this.startingWeaponScreen, "uiService", this.uiService);
            SetPrivateField(typeof(UIScreen), this.startingWeaponScreen, "id", "StartingWeapon");
            SetPrivateField(typeof(UIScreen), this.startingWeaponScreen, "pausesGameplay", false);

            SetPrivateField(this.uiRoot, "startingWeaponScreen", this.startingWeaponScreen);
            this.uiService.Initialize(this.uiRoot);

            var counterGo = this.Track(new GameObject(
                "WeaponsCounter",
                typeof(BoxCollider),
                typeof(HubStartingWeaponInteractable)));
            counterGo.GetComponent<BoxCollider>().isTrigger = true;
            this.interactable = counterGo.GetComponent<HubStartingWeaponInteractable>();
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
        public void HubPrefab_ContainsStartingWeaponInteractable()
        {
            var hub = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Content/Hub/Hub.prefab");
            Assert.That(hub, Is.Not.Null);
            Assert.That(
                hub.GetComponentInChildren<HubStartingWeaponInteractable>(true),
                Is.Not.Null,
                "Hub.prefab must include HubStartingWeaponInteractable.");
        }

        [Test]
        public void UIRootPrefab_WiresStartingWeaponScreen()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Content/UI/UIRoot.prefab");
            Assert.That(root, Is.Not.Null);
            var uiRoot = root.GetComponent<UIRoot>();
            Assert.That(uiRoot, Is.Not.Null);
            var screen = typeof(UIRoot)
                .GetField("startingWeaponScreen", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(uiRoot);
            Assert.That(screen, Is.Not.Null, "UIRoot.prefab must wire StartingWeaponScreen.");
        }

        [Test]
        public void TryOpenStartingWeapon_ShowsScreen()
        {
            Assert.IsNull(this.uiService.ActiveScreen);

            InvokePrivate(this.interactable, "TryOpenStartingWeapon");

            Assert.AreSame(this.startingWeaponScreen, this.uiService.ActiveScreen);
            Assert.IsTrue(this.startingWeaponScreen.IsVisible);
        }

        [Test]
        public void HubChromeUnavailable_HidesActiveStartingWeaponScreen()
        {
            InvokePrivate(this.interactable, "TryOpenStartingWeapon");
            Assert.AreSame(this.startingWeaponScreen, this.uiService.ActiveScreen);

            ISignalBus bus = this.signalBus;
            bus.Publish(new HubChromeAvailabilityChangedSignal { IsAvailable = false });

            Assert.IsNull(this.uiService.ActiveScreen);
            Assert.IsFalse(this.startingWeaponScreen.IsVisible);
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
    }
}
