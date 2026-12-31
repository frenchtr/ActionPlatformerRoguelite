using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.MetaShop;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Screens.EventDialog;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EventDialog;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Offering;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Framework
{
    public class UIServiceTests
    {
        private UIService service;
        private TimeClock clock;

        [SetUp]
        public void SetUp()
        {
            this.service = ScriptableObject.CreateInstance<UIService>();
            this.clock = new TimeClock();
        }

        [TearDown]
        public void TearDown()
        {
            this.clock.Dispose();
            Time.timeScale = 1f;
            if (this.service != null)
            {
                this.service.Dispose();
                Object.DestroyImmediate(this.service);
                this.service = null;
            }
        }

        [Test]
        public void Unbound_NavigationNoOps_AndPushBossOfferingReturnsFalse()
        {
            var screen = CreateScreen("unbound", pauses: false);

            Assert.IsFalse(this.service.IsBound);
            Assert.IsNull(this.service.ActiveScreen);
            Assert.AreEqual(0, this.service.OverlayCount);

            Assert.DoesNotThrow(() => this.service.Show(screen));
            Assert.DoesNotThrow(() => this.service.Hide());
            Assert.DoesNotThrow(() => this.service.PushOverlay(screen));
            Assert.IsNull(this.service.PopOverlay());
            Assert.IsFalse(this.service.PopOverlay(screen));
            Assert.DoesNotThrow(() => this.service.NotifyOfferingClosed());
            Assert.IsFalse(this.service.PushBossOffering());
            Assert.IsFalse(this.service.CanOpenOfferingWindow);
            Assert.IsFalse(this.service.PushEventDialog("line", "a", "b", "c", _ => { }));
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(1f, this.clock.Scale);

            Assert.IsFalse(screen.gameObject.activeSelf);
            Object.DestroyImmediate(screen.gameObject);
        }

        [Test]
        public void Bound_ShowAndHide_MatchController()
        {
            var layers = CreateLayers();
            var root = CreateBoundRoot(layers);
            var first = CreateScreen("first", pauses: false);
            var second = CreateScreen("second", pauses: false);

            this.service.Show(first);
            Assert.AreSame(first, this.service.ActiveScreen);
            Assert.IsTrue(first.gameObject.activeSelf);

            this.service.Show(second);
            Assert.AreSame(second, this.service.ActiveScreen);
            Assert.IsFalse(first.gameObject.activeSelf);
            Assert.IsTrue(second.gameObject.activeSelf);

            this.service.Hide();
            Assert.IsNull(this.service.ActiveScreen);
            Assert.IsFalse(second.gameObject.activeSelf);

            Object.DestroyImmediate(first.gameObject);
            Object.DestroyImmediate(second.gameObject);
            Object.DestroyImmediate(root.gameObject);
            DestroyLayers(layers);
        }

        [Test]
        public void Bound_PushAndPopOverlay_MatchController()
        {
            var layers = CreateLayers();
            var root = CreateBoundRoot(layers);
            var overlay = CreateScreen("overlay", pauses: true);
            Time.timeScale = 1f;

            this.service.PushOverlay(overlay);
            Assert.AreEqual(1, this.service.OverlayCount);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(overlay.gameObject.activeSelf);

            Assert.AreSame(overlay, this.service.PopOverlay());
            Assert.AreEqual(0, this.service.OverlayCount);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(overlay.gameObject.activeSelf);

            Object.DestroyImmediate(overlay.gameObject);
            Object.DestroyImmediate(root.gameObject);
            DestroyLayers(layers);
        }

        [Test]
        public void Dispose_ClearsBind_SoLaterCallsNoOp()
        {
            var layers = CreateLayers();
            var root = CreateBoundRoot(layers);
            var screen = CreateScreen("screen", pauses: false);

            Assert.IsTrue(this.service.IsBound);
            this.service.Show(screen);
            Assert.AreSame(screen, this.service.ActiveScreen);

            this.service.Dispose(root);
            Assert.IsFalse(this.service.IsBound);
            Assert.IsNull(this.service.ActiveScreen);

            var other = CreateScreen("other", pauses: false);
            this.service.Show(other);
            Assert.IsFalse(other.gameObject.activeSelf);
            Assert.IsFalse(this.service.PushBossOffering());

            Object.DestroyImmediate(screen.gameObject);
            Object.DestroyImmediate(other.gameObject);
            Object.DestroyImmediate(root.gameObject);
            DestroyLayers(layers);
        }

        [Test]
        public void Dispose_OtherRoot_DoesNotClearBind()
        {
            var layers = CreateLayers();
            var root = CreateBoundRoot(layers);
            var decoy = new GameObject("DecoyRoot", typeof(UIRoot)).GetComponent<UIRoot>();

            Assert.IsTrue(this.service.IsBound);
            this.service.Dispose(decoy);
            Assert.IsTrue(this.service.IsBound);

            Object.DestroyImmediate(decoy.gameObject);
            Object.DestroyImmediate(root.gameObject);
            DestroyLayers(layers);
        }

        [Test]
        public void PushBossOffering_ReturnsFalseAndClearsOverlay_WhenBossOfferingDrawsNoChoices()
        {
            var layers = CreateLayers();
            var root = CreateBoundRoot(layers);
            var coordinator = root.gameObject.AddComponent<RunUiCoordinator>();
            SetPrivateField(root, "runUiCoordinator", coordinator);
            SetPrivateField(coordinator, "uiRoot", root);

            var offeringGo = new GameObject("OfferingScreen", typeof(RectTransform));
            offeringGo.SetActive(false);

            var view = offeringGo.AddComponent<OfferingMenuView>();
            var offeringScreen = offeringGo.AddComponent<OfferingScreen>();
            var signalBus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var defaultPool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            var emptyBossPool = ScriptableObject.CreateInstance<CompositeOfferingPool>();

            var screenType = typeof(OfferingScreen);
            screenType.GetField("view", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(offeringScreen, view);
            screenType.GetField("signalBus", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(offeringScreen, signalBus);
            screenType.GetField("pool", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(offeringScreen, defaultPool);
            screenType.GetField("bossRewardPool", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(offeringScreen, emptyBossPool);
            var rewards = ScriptableObject.CreateInstance<RewardService>();
            screenType.GetField("rewardService", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(offeringScreen, rewards);
            screenType.GetField("uiService", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(offeringScreen, this.service);

            typeof(UIRoot)
                .GetField("offeringScreen", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(root, offeringScreen);

            var pushed = this.service.PushBossOffering();

            Assert.IsFalse(pushed);
            Assert.IsFalse(offeringScreen.IsShowingChoices);
            Assert.AreEqual(0, this.service.OverlayCount);
            Assert.AreEqual(0, coordinator.PendingLevelUpCount);
            Assert.IsFalse(coordinator.IsHandOpen);

            Object.DestroyImmediate(rewards);
            Object.DestroyImmediate(emptyBossPool);
            Object.DestroyImmediate(defaultPool);
            Object.DestroyImmediate(signalBus);
            Object.DestroyImmediate(offeringGo);
            Object.DestroyImmediate(root.gameObject);
            DestroyLayers(layers);
        }

        [Test]
        public void PushEventDialog_UnboundOrMissingScreen_ReturnsFalseAndDoesNotPause()
        {
            Time.timeScale = 1f;
            Assert.IsFalse(this.service.PushEventDialog("line", "a", "b", "c", _ => { }));
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(1f, this.clock.Scale);

            var layers = CreateLayers();
            var root = CreateBoundRoot(layers);
            Time.timeScale = 1f;

            Assert.IsFalse(this.service.PushEventDialog("line", "a", "b", "c", _ => { }));
            Assert.AreEqual(0, this.service.OverlayCount);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(1f, this.clock.Scale);
            Assert.IsFalse(this.service.PushEventDialog(" ", "a", "b", "c", _ => { }));
            Assert.AreEqual(1f, this.clock.Scale);

            var dialogGo = new GameObject("EventDialog", typeof(RectTransform));
            dialogGo.SetActive(false);
            var view = dialogGo.AddComponent<EventDialogView>();
            var dialog = dialogGo.AddComponent<EventDialogScreen>();
            SetPrivateField(dialog, "view", view);
            SetPrivateField(dialog, "uiService", this.service);
            SetPrivateField(typeof(UIScreen), dialog, "pausesGameplay", true);
            SetPrivateField(root, "eventDialogScreen", dialog);

            var choices = 0;
            Assert.IsTrue(this.service.PushEventDialog(
                "line",
                "a",
                "b",
                "c",
                _ => choices++));
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(dialog.IsOpen);
            Assert.IsTrue(dialog.TryChoose(2));
            Assert.AreEqual(1, choices);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(0, this.service.OverlayCount);

            Object.DestroyImmediate(dialogGo);
            Object.DestroyImmediate(root.gameObject);
            DestroyLayers(layers);
        }

        [Test]
        public void PushEventDialog_OneOptionOpens_FourOptionsDoNot()
        {
            var layers = CreateLayers();
            var root = CreateBoundRoot(layers);
            var dialogGo = new GameObject("EventDialog", typeof(RectTransform));
            dialogGo.SetActive(false);
            var view = dialogGo.AddComponent<EventDialogView>();
            var dialog = dialogGo.AddComponent<EventDialogScreen>();
            SetPrivateField(dialog, "view", view);
            SetPrivateField(dialog, "uiService", this.service);
            SetPrivateField(typeof(UIScreen), dialog, "pausesGameplay", true);
            SetPrivateField(root, "eventDialogScreen", dialog);

            Assert.IsFalse(this.service.PushEventDialog("line", new[] { "a", "b", "c", "d" }, _ => { }));
            Assert.IsFalse(dialog.IsOpen);

            var choices = 0;
            Assert.IsTrue(this.service.PushEventDialog("line", new[] { "Only" }, _ => choices++));
            Assert.IsTrue(dialog.IsOpen);
            Assert.AreEqual("Only", dialog.OpenOptions[0]);
            Assert.IsTrue(dialog.TryChoose(0));
            Assert.AreEqual(1, choices);
            Assert.IsFalse(dialog.IsOpen);

            Object.DestroyImmediate(dialogGo);
            Object.DestroyImmediate(root.gameObject);
            DestroyLayers(layers);
            Time.timeScale = 1f;
        }

        [Test]
        public void Unbound_ShowAndHideMetaShop_ReturnFalse()
        {
            Assert.IsFalse(this.service.ShowMetaShop());
            Assert.IsFalse(this.service.HideMetaShop());
        }

        [Test]
        public void Bound_ShowAndHideMetaShop_ReturnFalseWhenScreenUnassigned()
        {
            var layers = CreateLayers();
            var root = CreateBoundRoot(layers);

            Assert.IsFalse(this.service.ShowMetaShop());
            Assert.IsFalse(this.service.HideMetaShop());
            Assert.IsNull(this.service.ActiveScreen);

            Object.DestroyImmediate(root.gameObject);
            DestroyLayers(layers);
        }

        [Test]
        public void Bound_ShowAndHideMetaShop_ShowsAndHidesWiredScreen()
        {
            var layers = CreateLayers();
            var root = CreateBoundRoot(layers);
            var metaShop = CreateMetaShopScreen();
            SetPrivateField(root, "metaShopScreen", metaShop);

            Assert.IsTrue(this.service.ShowMetaShop());
            Assert.AreSame(metaShop, this.service.ActiveScreen);
            Assert.IsTrue(metaShop.IsVisible);
            Assert.IsTrue(metaShop.gameObject.activeSelf);

            Assert.IsTrue(this.service.HideMetaShop());
            Assert.IsNull(this.service.ActiveScreen);
            Assert.IsFalse(metaShop.IsVisible);
            Assert.IsFalse(metaShop.gameObject.activeSelf);

            Object.DestroyImmediate(metaShop.gameObject);
            Object.DestroyImmediate(root.gameObject);
            DestroyLayers(layers);
        }

        [Test]
        public void Bound_HideMetaShop_WhenOtherScreenActive_ReturnsFalseAndLeavesOtherActive()
        {
            var layers = CreateLayers();
            var root = CreateBoundRoot(layers);
            var metaShop = CreateMetaShopScreen();
            var other = CreateScreen("other", pauses: false);
            SetPrivateField(root, "metaShopScreen", metaShop);

            this.service.Show(other);
            Assert.IsFalse(this.service.HideMetaShop());
            Assert.AreSame(other, this.service.ActiveScreen);
            Assert.IsTrue(other.gameObject.activeSelf);

            Object.DestroyImmediate(other.gameObject);
            Object.DestroyImmediate(metaShop.gameObject);
            Object.DestroyImmediate(root.gameObject);
            DestroyLayers(layers);
        }

        private UIRoot CreateBoundRoot(Dictionary<UILayerId, UILayer> layers)
        {
            var go = new GameObject("UIRoot", typeof(UIRoot));
            var root = go.GetComponent<UIRoot>();
            var controller = new UIController(layers, this.clock);
            typeof(UIRoot)
                .GetField("controller", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(root, controller);
            this.service.Initialize(root);
            return root;
        }

        private static Dictionary<UILayerId, UILayer> CreateLayers()
        {
            var map = new Dictionary<UILayerId, UILayer>();
            foreach (UILayerId id in System.Enum.GetValues(typeof(UILayerId)))
            {
                var go = new GameObject(id.ToString(), typeof(RectTransform), typeof(UILayer));
                var layer = go.GetComponent<UILayer>();
                layer.Configure(id, null);
                map[id] = layer;
            }

            return map;
        }

        private static void DestroyLayers(Dictionary<UILayerId, UILayer> layers)
        {
            foreach (var layer in layers.Values)
            {
                if (layer != null)
                {
                    Object.DestroyImmediate(layer.gameObject);
                }
            }
        }

        private static TestScreen CreateScreen(string id, bool pauses)
        {
            var go = new GameObject(id, typeof(RectTransform), typeof(TestScreen));
            go.SetActive(false);
            var screen = go.GetComponent<TestScreen>();
            screen.Configure(id, pauses);
            return screen;
        }

        private static MetaShopScreen CreateMetaShopScreen()
        {
            var go = new GameObject("MetaShop", typeof(RectTransform));
            go.SetActive(false);
            var view = go.AddComponent<MetaShopView>();
            SetPrivateField(view, "root", go);
            var screen = go.AddComponent<MetaShopScreen>();
            SetPrivateField(screen, "view", view);
            SetPrivateField(typeof(UIScreen), screen, "id", "MetaShop");
            SetPrivateField(typeof(UIScreen), screen, "pausesGameplay", false);
            return screen;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            SetPrivateField(target.GetType(), target, fieldName, value);
        }

        private static void SetPrivateField(System.Type type, object target, string fieldName, object value)
        {
            type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(target, value);
        }

        private sealed class TestScreen : UIScreen
        {
            public void Configure(string id, bool pauses)
            {
                var soType = typeof(UIScreen);
                soType.GetField("id", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.SetValue(this, id);
                soType.GetField("pausesGameplay", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.SetValue(this, pauses);
            }
        }
    }
}
