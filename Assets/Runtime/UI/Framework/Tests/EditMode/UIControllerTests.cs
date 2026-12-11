using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Framework
{
    public class UIControllerTests
    {
        private TimeClock clock;

        [SetUp]
        public void SetUp()
        {
            this.clock = new TimeClock();
        }

        [TearDown]
        public void TearDown()
        {
            this.clock.Dispose();
            Time.timeScale = 1f;
        }

        [Test]
        public void BackgroundClick_KeepsSelectionWhileAMenuIsOpen()
        {
            var eventSystemGo = new GameObject("MenuSelectionEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var module = eventSystemGo.GetComponent<InputSystemUIInputModule>();
            module.deselectOnBackgroundClick = false;

            var layers = CreateLayers();
            UIScreen screen = null;
            UIScreen overlay = null;
            try
            {
                var controller = new UIController(layers, this.clock);
                Assert.That(module.deselectOnBackgroundClick, Is.True, "An empty stack leaves background clicks able to clear a HUD widget.");

                screen = CreateScreen("shop", pauses: false);
                controller.Show(screen);
                Assert.That(module.deselectOnBackgroundClick, Is.False);

                overlay = CreateScreen("pause", pauses: false);
                controller.PushOverlay(overlay);
                controller.Hide();
                Assert.That(module.deselectOnBackgroundClick, Is.False, "An open overlay keeps the highlight when the screen underneath closes.");

                controller.PopOverlay();
                Assert.That(module.deselectOnBackgroundClick, Is.True);
            }
            finally
            {
                if (screen != null)
                {
                    Object.DestroyImmediate(screen.gameObject);
                }

                if (overlay != null)
                {
                    Object.DestroyImmediate(overlay.gameObject);
                }

                Object.DestroyImmediate(eventSystemGo);
                DestroyLayers(layers);
            }
        }

        [Test]
        public void Show_ReplacesExclusiveScreen()
        {
            var layers = CreateLayers();
            var controller = new UIController(layers, this.clock);
            var first = CreateScreen("first", pauses: false);
            var second = CreateScreen("second", pauses: false);

            controller.Show(first);
            Assert.AreSame(first, controller.ActiveScreen);
            Assert.IsTrue(first.gameObject.activeSelf);

            controller.Show(second);
            Assert.AreSame(second, controller.ActiveScreen);
            Assert.IsFalse(first.gameObject.activeSelf);
            Assert.IsTrue(second.gameObject.activeSelf);

            Object.DestroyImmediate(first.gameObject);
            Object.DestroyImmediate(second.gameObject);
            DestroyLayers(layers);
        }

        [Test]
        public void PushOverlay_ThenPop_RestoresStackAndPause()
        {
            var layers = CreateLayers();
            var controller = new UIController(layers, this.clock);
            var overlay = CreateScreen("offering", pauses: true);
            Time.timeScale = 1f;

            controller.PushOverlay(overlay);
            Assert.AreEqual(1, controller.OverlayCount);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(overlay.gameObject.activeSelf);

            controller.PopOverlay();
            Assert.AreEqual(0, controller.OverlayCount);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(overlay.gameObject.activeSelf);

            Object.DestroyImmediate(overlay.gameObject);
            DestroyLayers(layers);
        }

        [Test]
        public void PopOverlay_SpecificScreen_OnlyWhenTop()
        {
            var layers = CreateLayers();
            var controller = new UIController(layers, this.clock);
            var bottom = CreateScreen("bottom", pauses: false);
            var top = CreateScreen("top", pauses: false);

            controller.PushOverlay(bottom);
            controller.PushOverlay(top);

            Assert.IsFalse(controller.PopOverlay(bottom));
            Assert.AreEqual(2, controller.OverlayCount);
            Assert.IsTrue(controller.PopOverlay(top));
            Assert.AreEqual(1, controller.OverlayCount);

            Object.DestroyImmediate(bottom.gameObject);
            Object.DestroyImmediate(top.gameObject);
            DestroyLayers(layers);
        }

        [Test]
        public void SetUnpausedTimeScale_DuringPause_RestoresChosenScale()
        {
            var layers = CreateLayers();
            var controller = new UIController(layers, this.clock);
            var overlay = CreateScreen("offering", pauses: true);
            controller.SetUnpausedTimeScale(4f);

            controller.PushOverlay(overlay);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(4f, controller.UnpausedTimeScale);

            controller.SetUnpausedTimeScale(2f);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(2f, controller.UnpausedTimeScale);

            controller.PopOverlay();
            Assert.AreEqual(2f, Time.timeScale);

            Object.DestroyImmediate(overlay.gameObject);
            DestroyLayers(layers);
        }

        [Test]
        public void UnpausedTimeScale_LeavesPauseScopeOutOfTheProduct()
        {
            var layers = CreateLayers();
            var controller = new UIController(layers, this.clock);
            var overlay = CreateScreen("pause", pauses: true);
            var debug = this.clock.CreateScope(0.5f);
            controller.SetUnpausedTimeScale(4f);

            controller.PushOverlay(overlay);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(2f, controller.UnpausedTimeScale);

            controller.PopOverlay();
            Assert.AreEqual(2f, Time.timeScale);
            Assert.AreEqual(2f, controller.UnpausedTimeScale);

            debug.Dispose();
            Object.DestroyImmediate(overlay.gameObject);
            DestroyLayers(layers);
        }

        [Test]
        public void Show_DisablesHudRaycasterUntilTheMenuCloses()
        {
            var layers = CreateLayers();
            var canvasGo = new GameObject(
                "HUDCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(layers[UILayerId.HUD].transform, false);
            var raycaster = canvasGo.GetComponent<GraphicRaycaster>();
            var controller = new UIController(layers, this.clock);
            var screen = CreateScreen("abilities", pauses: false);

            Assert.IsTrue(raycaster.enabled);

            controller.Show(screen);
            Assert.IsFalse(raycaster.enabled);

            controller.Hide();
            Assert.IsTrue(raycaster.enabled);

            Object.DestroyImmediate(screen.gameObject);
            DestroyLayers(layers);
        }

        [Test]
        public void SetSystemContentActive_SurvivesScreenRefresh()
        {
            var layers = CreateLayers();
            var controller = new UIController(layers, this.clock);
            var screen = CreateScreen("pause", pauses: false);

            Assert.IsFalse(controller.SystemContentActive);

            controller.SetSystemContentActive(true);
            Assert.IsTrue(controller.SystemContentActive);

            controller.Show(screen);
            Assert.IsTrue(controller.SystemContentActive);

            controller.Hide();
            Assert.IsTrue(controller.SystemContentActive);

            controller.SetSystemContentActive(false);
            Assert.IsFalse(controller.SystemContentActive);

            Object.DestroyImmediate(screen.gameObject);
            DestroyLayers(layers);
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

        private sealed class TestScreen : UIScreen
        {
            public void Configure(string id, bool pauses)
            {
                var soType = typeof(UIScreen);
                soType.GetField("id", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?.SetValue(this, id);
                soType.GetField("pausesGameplay", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?.SetValue(this, pauses);
            }
        }
    }
}
