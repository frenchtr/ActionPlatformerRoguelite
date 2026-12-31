using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Homes.SignatureAbility;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Homes
{
    public class HubSignatureAbilityInteractableTests
    {
        private readonly List<Object> createdObjects = new();

        private ScriptableSignalBus signalBus;
        private UIService uiService;
        private TimeClock clock;
        private SignatureAbilityScreen screen;
        private HubSignatureAbilityInteractable interactable;

        [SetUp]
        public void SetUp()
        {
            this.clock = new TimeClock();
            Time.timeScale = 1f;
            this.signalBus = this.Track(ScriptableObject.CreateInstance<ScriptableSignalBus>());
            this.uiService = this.Track(ScriptableObject.CreateInstance<UIService>());

            var layers = this.CreateLayers();
            var rootGo = this.Track(new GameObject("UIRoot", typeof(UIRoot)));
            var uiRoot = rootGo.GetComponent<UIRoot>();
            var controller = new UIController(layers, this.clock);
            SetPrivateField(uiRoot, "controller", controller);

            var screenGo = this.Track(new GameObject("SignatureAbilities", typeof(RectTransform)));
            screenGo.SetActive(false);
            this.screen = screenGo.AddComponent<SignatureAbilityScreen>();
            SetPrivateField(typeof(UIScreen), this.screen, "id", "SignatureAbilities");
            SetPrivateField(typeof(UIScreen), this.screen, "pausesGameplay", false);
            SetPrivateField(uiRoot, "signatureAbilityScreen", this.screen);
            this.uiService.Initialize(uiRoot);

            var counterGo = this.Track(new GameObject(
                "AbilityCounter",
                typeof(BoxCollider),
                typeof(HubSignatureAbilityInteractable)));
            counterGo.GetComponent<BoxCollider>().isTrigger = true;
            this.interactable = counterGo.GetComponent<HubSignatureAbilityInteractable>();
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
        public void HubPrefab_ContainsAbilityCounter()
        {
            var hub = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Content/Homes/Hub.prefab");
            Assert.That(hub, Is.Not.Null);
            var counter = hub.GetComponentInChildren<HubSignatureAbilityInteractable>(true);
            Assert.That(counter, Is.Not.Null);
            Assert.That(counter.name, Is.EqualTo("AbilityCounter"));
            Assert.That(counter.transform.localPosition.x, Is.EqualTo(3f));
        }

        [Test]
        public void TryOpen_ShowsSignatureAbilityScreen()
        {
            Assert.IsNull(this.uiService.ActiveScreen);

            InvokePrivate(this.interactable, "TryOpenSignatureAbilities");

            Assert.AreSame(this.screen, this.uiService.ActiveScreen);
            Assert.IsTrue(this.screen.IsVisible);
        }

        [Test]
        public void HubChromeUnavailable_HidesTheScreen()
        {
            InvokePrivate(this.interactable, "TryOpenSignatureAbilities");
            Assert.AreSame(this.screen, this.uiService.ActiveScreen);

            ISignalBus bus = this.signalBus;
            bus.Publish(new HubChromeAvailabilityChangedSignal { IsAvailable = false });

            Assert.IsNull(this.uiService.ActiveScreen);
            Assert.IsFalse(this.screen.IsVisible);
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
