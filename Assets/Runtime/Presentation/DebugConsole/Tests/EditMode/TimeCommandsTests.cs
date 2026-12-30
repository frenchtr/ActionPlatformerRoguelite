using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using QFSW.QC;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Commands;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Playtest;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Tests.EditMode
{
    public class TimeCommandsTests
    {
        private TimeClock clock;
        private UIController controller;
        private Dictionary<UILayerId, UILayer> layers;

        [SetUp]
        public void SetUp()
        {
            this.clock = new TimeClock();
            this.layers = new Dictionary<UILayerId, UILayer>();
            this.controller = new UIController(this.layers, this.clock);
            Time.timeScale = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            TimeCommands.ReleaseFallbackScope();
            this.clock.Dispose();
            Time.timeScale = 1f;
            foreach (var layer in this.layers.Values)
            {
                if (layer != null)
                {
                    UnityEngine.Object.DestroyImmediate(layer.gameObject);
                }
            }
        }

        [Test]
        public void SetScale_SetsRunningSpeed()
        {
            var reply = TimeCommands.SetScale(2f, this.clock, this.controller, null);

            Assert.AreEqual(2f, this.clock.Scale);
            Assert.AreEqual(2f, Time.timeScale);
            Assert.AreEqual(2f, this.controller.RunningTimeScale);
            Assert.AreEqual(2f, this.controller.UnpausedTimeScale);
            Assert.AreEqual("timeScale=2 unpaused=2", reply);
        }

        [Test]
        public void SetScale_ReplacesPreviousSpeed()
        {
            TimeCommands.SetScale(4f, this.clock, this.controller, null);

            TimeCommands.SetScale(2f, this.clock, this.controller, null);

            Assert.AreEqual(2f, this.clock.Scale);
            Assert.AreEqual(2f, this.controller.RunningTimeScale);
        }

        [Test]
        public void SetScale_DuringPause_RestoresChosenSpeed()
        {
            this.UseLayers();
            var overlay = CreateScreen("pause", pauses: true);
            this.controller.PushOverlay(overlay);

            var reply = TimeCommands.SetScale(2f, this.clock, this.controller, null);

            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(2f, this.controller.RunningTimeScale);
            Assert.AreEqual("timeScale=0 unpaused=2 (paused)", reply);

            this.controller.PopOverlay();
            Assert.AreEqual(2f, Time.timeScale);
            Assert.AreEqual("timeScale=2 unpaused=2", TimeCommands.Describe(this.clock, this.controller));

            UnityEngine.Object.DestroyImmediate(overlay.gameObject);
        }

        [Test]
        public void Pause_AfterSetScale_RestoresChosenSpeed()
        {
            this.UseLayers();
            TimeCommands.SetScale(2f, this.clock, this.controller, null);
            var overlay = CreateScreen("pause", pauses: true);

            this.controller.PushOverlay(overlay);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(2f, this.controller.UnpausedTimeScale);

            this.controller.PopOverlay();
            Assert.AreEqual(2f, Time.timeScale);

            UnityEngine.Object.DestroyImmediate(overlay.gameObject);
        }

        [Test]
        public void SetScale_RejectsNegative_AndLeavesPreviousSpeed()
        {
            TimeCommands.SetScale(2f, this.clock, this.controller, null);

            var reply = TimeCommands.SetScale(-1f, this.clock, this.controller, null);

            Assert.AreEqual(2f, this.clock.Scale);
            Assert.AreEqual(2f, this.controller.RunningTimeScale);
            Assert.AreEqual("time.scale must be >= 0. Current=2.", reply);
        }

        [Test]
        public void SetScale_ZeroPauses_AndOneRestores()
        {
            var paused = TimeCommands.SetScale(0f, this.clock, this.controller, null);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(0f, this.controller.RunningTimeScale);
            Assert.AreEqual("timeScale=0 unpaused=0 (paused)", paused);

            var restored = TimeCommands.SetScale(1f, this.clock, this.controller, null);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(1f, this.controller.RunningTimeScale);
            Assert.AreEqual("timeScale=1 unpaused=1", restored);
        }

        [Test]
        public void SetScale_HitstopStillMultiplies_AndRunningSpeedStays()
        {
            var hitstop = this.clock.CreateScope(0.5f);

            var reply = TimeCommands.SetScale(2f, this.clock, this.controller, null);

            Assert.AreEqual(1f, this.clock.Scale);
            Assert.AreEqual(2f, this.controller.RunningTimeScale);
            Assert.AreEqual("timeScale=1 unpaused=2 (another scope is scaling time)", reply);

            hitstop.Dispose();
            Assert.AreEqual(2f, this.clock.Scale);
            Assert.AreEqual("timeScale=2 unpaused=2", TimeCommands.Describe(this.clock, this.controller));
        }

        [Test]
        public void SetScale_MissingClock_ReturnsNotInitialized()
        {
            var bare = new UIController(new Dictionary<UILayerId, UILayer>(), null);

            var reply = TimeCommands.SetScale(2f, null, bare, null);

            Assert.AreEqual("Time service is not initialized.", reply);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void FallbackScope_Replaces_AndClearsAtOne()
        {
            TimeCommands.SetScale(4f, this.clock, null, null);
            TimeCommands.SetScale(2f, this.clock, null, null);

            Assert.AreEqual(2f, this.clock.Scale);
            Assert.AreEqual("timeScale=2 unpaused=2", TimeCommands.Describe(this.clock, null));

            TimeCommands.SetScale(1f, this.clock, null, null);
            Assert.AreEqual(1f, this.clock.Scale);
            Assert.AreEqual("timeScale=1 unpaused=1", TimeCommands.Describe(this.clock, null));
        }

        [Test]
        public void ControllerWrite_DropsFallbackScope()
        {
            TimeCommands.SetScale(2f, this.clock, null, null);

            var reply = TimeCommands.SetScale(3f, this.clock, this.controller, null);

            Assert.AreEqual(3f, this.clock.Scale);
            Assert.AreEqual(3f, this.controller.RunningTimeScale);
            Assert.AreEqual("timeScale=3 unpaused=3", reply);
        }

        [Test]
        public void WatchScale_ReplacesFallbackScope()
        {
            var service = ScriptableObject.CreateInstance<ScriptableTimeService>();
            var rootGo = new GameObject("ui-root");
            rootGo.SetActive(false);
            var root = rootGo.AddComponent<UIRoot>();
            typeof(UIRoot).GetField("timeService", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(root, service);
            // AddComponent can run Awake before the service is assigned. Run it again so the
            // controller is built against this clock.
            typeof(UIRoot).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(root, null);

            var sessionGo = new GameObject("watch");
            var session = sessionGo.AddComponent<BotSession>();
            typeof(BotSession).GetField("uiRoot", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(session, root);

            var watchClock = service.Gameplay;
            try
            {
                TimeCommands.SetScale(2f, watchClock, null, null);
                Assert.AreEqual(2f, watchClock.Scale);

                var reply = TimeCommands.SetScale(3f, watchClock, null, session);

                Assert.AreEqual(3f, watchClock.Scale);
                Assert.AreEqual(3f, root.Controller.RunningTimeScale);
                Assert.AreEqual("timeScale=3 unpaused=3", reply);
            }
            finally
            {
                TimeCommands.ReleaseFallbackScope();
                UnityEngine.Object.DestroyImmediate(sessionGo);
                UnityEngine.Object.DestroyImmediate(rootGo);
                service.Dispose();
                UnityEngine.Object.DestroyImmediate(service);
                Time.timeScale = 1f;
            }
        }

        private void UseLayers()
        {
            foreach (UILayerId id in Enum.GetValues(typeof(UILayerId)))
            {
                var go = new GameObject(id.ToString(), typeof(RectTransform), typeof(UILayer));
                var layer = go.GetComponent<UILayer>();
                layer.Configure(id, null);
                this.layers[id] = layer;
            }

            this.controller = new UIController(this.layers, this.clock);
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
                soType.GetField("id", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(this, id);
                soType.GetField("pausesGameplay", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(this, pauses);
            }
        }
    }

    public class BuiltinTimeScaleScanRuleTests
    {
        [Test]
        public void RejectsBuiltinTimeScaleCommand()
        {
            var assembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(candidate => candidate.GetName().Name == "QFSW.QC.Extras");
            Assert.IsNotNull(assembly);
            var builtin = assembly.GetType("QFSW.QC.Extras.TimeCommands");
            Assert.IsNotNull(builtin);

            var rule = new BuiltinTimeScaleScanRule();
            Assert.AreEqual(ScanRuleResult.Reject, rule.ShouldScan(builtin));
            Assert.AreEqual(ScanRuleResult.Accept, rule.ShouldScan(typeof(TimeCommands)));
        }
    }
}
