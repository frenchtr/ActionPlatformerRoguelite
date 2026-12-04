#if UNITY_EDITOR
using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HubMetaShopEntry;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.PlayMode.UI.HUD.HubMetaShopEntry
{
    public class HubMetaShopEntryPlayModeTests
    {
        private const string UIRootPrefabPath = "Assets/Runtime/UI/UIRoot.prefab";
        private const string UIServiceAssetPath = "Assets/Runtime/UI/Framework/UI Service.asset";
        private const string SignalBusAssetPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";

        private GameObject uiRootInstance;
        private UIRoot uiRoot;
        private UIService uiService;
        private ISignalBus signalBus;

        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;

            this.uiService = AssetDatabase.LoadAssetAtPath<UIService>(UIServiceAssetPath);
            Assert.That(this.uiService, Is.Not.Null);

            this.signalBus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusAssetPath);
            Assert.That(this.signalBus, Is.Not.Null);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.uiService != null && this.uiService.IsBound)
            {
                this.uiService.Hide();
            }

            if (this.uiRootInstance != null)
            {
                Object.Destroy(this.uiRootInstance);
                this.uiRootInstance = null;
            }

            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator UIRootPrefab_ClickingHubButton_OpensMetaShop_AndCloseAndHubExitDismissIt()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"\[HealthBar\] No HealthBehaviour/Health available for the player\."));

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(UIRootPrefabPath);
            Assert.That(prefab, Is.Not.Null);

            this.uiRootInstance = Object.Instantiate(prefab);
            this.uiRoot = this.uiRootInstance.GetComponent<UIRoot>();
            Assert.That(this.uiRoot, Is.Not.Null);
            yield return null;

            var entryView = this.uiRootInstance.GetComponentInChildren<HubMetaShopEntryView>(true);
            Assert.That(entryView, Is.Not.Null, "HubMetaShopEntryView should exist under UIRoot/HUD.");

            var openButton = entryView.GetComponentInChildren<Button>(true);
            Assert.That(openButton, Is.Not.Null, "OpenShopButton should exist under HubMetaShopEntry.");

            var metaShop = this.uiRoot.MetaShopScreen;
            Assert.That(metaShop, Is.Not.Null, "UIRoot should have MetaShopScreen wired.");
            Assert.That(metaShop.gameObject.activeSelf, Is.False, "MetaShop should start hidden.");

            openButton.onClick.Invoke();
            yield return null;

            Assert.That(this.uiService.ActiveScreen, Is.SameAs(metaShop));
            Assert.That(metaShop.IsVisible, Is.True);
            Assert.That(metaShop.gameObject.activeSelf, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(0f));

            Button closeButton = null;
            foreach (var button in metaShop.GetComponentsInChildren<Button>(true))
            {
                if (button.name == "CloseButton")
                {
                    closeButton = button;
                    break;
                }
            }

            Assert.That(closeButton, Is.Not.Null, "CloseButton should exist under MetaShop.");

            closeButton.onClick.Invoke();
            yield return null;

            Assert.That(this.uiService.ActiveScreen, Is.Null);
            Assert.That(metaShop.IsVisible, Is.False);
            Assert.That(metaShop.gameObject.activeSelf, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            openButton.onClick.Invoke();
            yield return null;
            Assert.That(this.uiService.ActiveScreen, Is.SameAs(metaShop));

            this.signalBus.Publish(new HubChromeAvailabilityChangedSignal { IsAvailable = false });
            yield return null;

            Assert.That(this.uiService.ActiveScreen, Is.Null);
            Assert.That(metaShop.gameObject.activeSelf, Is.False);
            Assert.That(entryView.gameObject.activeSelf, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }
    }
}
#endif
