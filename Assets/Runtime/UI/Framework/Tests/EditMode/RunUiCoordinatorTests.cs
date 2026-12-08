using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Framework
{
    public class RunUiCoordinatorTests
    {
        [Test]
        public void EnqueueLevelUp_DoesNotOpenOverlay_AndRaisesPendingCount()
        {
            var harness = Harness.Create();
            var changed = 0;
            harness.Coordinator.PendingLevelUpCountChanged += () => changed++;

            harness.Coordinator.EnqueueLevelUp();

            Assert.AreEqual(1, harness.Coordinator.PendingLevelUpCount);
            Assert.IsFalse(harness.Coordinator.IsOfferingOpen);
            Assert.AreEqual(0, harness.Root.Controller.OverlayCount);
            Assert.GreaterOrEqual(changed, 1);

            harness.Destroy();
        }

        [Test]
        public void TryOpenNextLevelUp_OpensOverlay_AndClearsPending()
        {
            var harness = Harness.Create();
            harness.Coordinator.EnqueueLevelUp();

            Assert.IsTrue(harness.Coordinator.TryOpenNextLevelUp());
            Assert.IsTrue(harness.Coordinator.IsOfferingOpen);
            Assert.AreEqual(0, harness.Coordinator.PendingLevelUpCount);
            Assert.AreEqual(1, harness.Root.Controller.OverlayCount);

            // OfferingScreen pops itself before NotifyOfferingClosed in production.
            harness.Root.Controller.PopOverlay();
            harness.Coordinator.NotifyOfferingClosed();
            Assert.IsFalse(harness.Coordinator.IsOfferingOpen);
            Assert.AreEqual(0, harness.Root.Controller.OverlayCount);

            harness.Destroy();
        }

        [Test]
        public void NotifyOfferingDismissed_RestoresTheLevelUpOnTheBadge()
        {
            var harness = Harness.Create();
            harness.Coordinator.EnqueueLevelUp();
            Assert.IsTrue(harness.Coordinator.TryOpenNextLevelUp());
            Assert.AreEqual(0, harness.Coordinator.PendingLevelUpCount);

            harness.Root.Controller.PopOverlay();
            harness.Coordinator.NotifyOfferingDismissed();

            Assert.IsFalse(harness.Coordinator.IsOfferingOpen);
            Assert.AreEqual(0, harness.Root.Controller.OverlayCount);
            Assert.AreEqual(1, harness.Coordinator.PendingLevelUpCount);

            harness.Destroy();
        }

        [Test]
        public void NotifyOfferingDismissed_WhileBossIsWaiting_OpensBossAndRestoresLevelUp()
        {
            var harness = Harness.Create(withBossPool: true);
            harness.Coordinator.EnqueueLevelUp();
            Assert.IsTrue(harness.Coordinator.TryOpenNextLevelUp());
            Assert.IsFalse(harness.Coordinator.EnqueueAndOpen(OfferingQueueKind.Boss));

            harness.Root.Controller.PopOverlay();
            harness.Coordinator.NotifyOfferingDismissed();

            Assert.IsTrue(harness.Coordinator.IsOfferingOpen);
            Assert.AreEqual(1, harness.Root.Controller.OverlayCount);
            Assert.AreEqual(1, harness.Coordinator.PendingLevelUpCount);

            harness.Destroy();
        }

        [Test]
        public void TryOpenNextLevelUp_WhenDrawFails_KeepsPendingAndDoesNotMarkOpen()
        {
            var harness = Harness.Create(drawablePools: false);
            harness.Coordinator.EnqueueLevelUp();

            Assert.IsFalse(harness.Coordinator.TryOpenNextLevelUp());
            Assert.IsFalse(harness.Coordinator.IsOfferingOpen);
            Assert.AreEqual(1, harness.Coordinator.PendingLevelUpCount);
            Assert.AreEqual(0, harness.Root.Controller.OverlayCount);

            harness.Destroy();
        }

        [Test]
        public void TryOpenNextLevelUp_ClearsStaleOpenFlag_WhenOverlayAlreadyGone()
        {
            var harness = Harness.Create();
            harness.Coordinator.EnqueueLevelUp();
            Assert.IsTrue(harness.Coordinator.TryOpenNextLevelUp());

            // Simulate a self-closed overlay that left the coordinator flag stuck.
            harness.Root.Controller.PopOverlay();
            SetField(harness.Coordinator, "isOfferingOpen", true);

            harness.Coordinator.EnqueueLevelUp();
            Assert.IsTrue(harness.Coordinator.TryOpenNextLevelUp());
            Assert.IsTrue(harness.Coordinator.IsOfferingOpen);
            Assert.AreEqual(1, harness.Root.Controller.OverlayCount);

            harness.Destroy();
        }

        [Test]
        public void EnqueueAndOpenElite_WhenIdle_OpensImmediately()
        {
            var harness = Harness.Create(withElitePool: true);

            Assert.IsTrue(harness.Coordinator.EnqueueAndOpen(OfferingQueueKind.Elite));
            Assert.IsTrue(harness.Coordinator.IsOfferingOpen);
            Assert.AreEqual(0, harness.Coordinator.PendingLevelUpCount);
            Assert.AreEqual(1, harness.Root.Controller.OverlayCount);

            harness.Destroy();
        }

        [Test]
        public void EnqueueAndOpenBoss_WhileLevelUpOpen_WaitsThenOpensOnClose()
        {
            var harness = Harness.Create(withBossPool: true);
            harness.Coordinator.EnqueueLevelUp();
            Assert.IsTrue(harness.Coordinator.TryOpenNextLevelUp());

            Assert.IsFalse(harness.Coordinator.EnqueueAndOpen(OfferingQueueKind.Boss));
            Assert.IsTrue(harness.Coordinator.IsOfferingOpen);

            harness.Root.Controller.PopOverlay();
            harness.Coordinator.NotifyOfferingClosed();

            Assert.IsTrue(harness.Coordinator.IsOfferingOpen);
            Assert.AreEqual(1, harness.Root.Controller.OverlayCount);

            harness.Destroy();
        }

        [Test]
        public void NotifyOfferingClosed_PrefersBossOverLevelUp()
        {
            var harness = Harness.Create(withBossPool: true);
            harness.Coordinator.EnqueueLevelUp();
            harness.Coordinator.EnqueueLevelUp();
            Assert.IsTrue(harness.Coordinator.TryOpenNextLevelUp());
            Assert.IsFalse(harness.Coordinator.EnqueueAndOpen(OfferingQueueKind.Boss));

            harness.Root.Controller.PopOverlay();
            harness.Coordinator.NotifyOfferingClosed();

            Assert.IsTrue(harness.Coordinator.IsOfferingOpen);
            Assert.AreEqual(1, harness.Coordinator.PendingLevelUpCount);

            harness.Destroy();
        }

        [Test]
        public void ClearForNewRun_DropsQueueAndOpenFlag()
        {
            var harness = Harness.Create();
            harness.Coordinator.EnqueueLevelUp();
            harness.Coordinator.EnqueueLevelUp();
            SetField(harness.Coordinator, "isOfferingOpen", true);
            SetField(harness.Coordinator, "openKind", OfferingQueueKind.LevelUp);

            var changed = 0;
            harness.Coordinator.PendingLevelUpCountChanged += () => changed++;
            harness.Coordinator.ClearForNewRun();

            Assert.AreEqual(0, harness.Coordinator.PendingLevelUpCount);
            Assert.IsFalse(harness.Coordinator.IsOfferingOpen);
            Assert.GreaterOrEqual(changed, 1);

            harness.Destroy();
        }

        [Test]
        public void RunEnded_ClearsPendingLevelUpQueue()
        {
            var harness = Harness.Create();
            var bus = new TravisRFrench.Signals.SignalBus();
            SetField(harness.Coordinator, "bus", bus);

            var onRunEnded = typeof(RunUiCoordinator).GetMethod(
                "OnRunEnded",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(onRunEnded);
            bus.Subscribe<TravisRFrench.ActionPlatformerRoguelite.Runtime.Run.RunEndedSignal>(
                signal => onRunEnded.Invoke(harness.Coordinator, new object[] { signal }));

            harness.Coordinator.EnqueueLevelUp();
            harness.Coordinator.EnqueueLevelUp();
            Assert.AreEqual(2, harness.Coordinator.PendingLevelUpCount);

            bus.Publish(new TravisRFrench.ActionPlatformerRoguelite.Runtime.Run.RunEndedSignal
            {
                Outcome = TravisRFrench.ActionPlatformerRoguelite.Runtime.Run.RunOutcome.Death,
            });

            Assert.AreEqual(0, harness.Coordinator.PendingLevelUpCount);
            Assert.IsFalse(harness.Coordinator.IsOfferingOpen);

            harness.Destroy();
        }

        private sealed class Harness
        {
            public UIRoot Root { get; private set; }
            public RunUiCoordinator Coordinator { get; private set; }
            public Dictionary<UILayerId, UILayer> Layers { get; private set; }
            private readonly List<Object> owned = new();

            public static Harness Create(
                bool withElitePool = false,
                bool withBossPool = false,
                bool drawablePools = true)
            {
                var harness = new Harness();
                harness.Layers = CreateLayers();
                foreach (var layer in harness.Layers.Values)
                {
                    harness.owned.Add(layer.gameObject);
                }

                var rootGo = new GameObject("UIRoot", typeof(UIRoot), typeof(RunUiCoordinator));
                harness.owned.Add(rootGo);
                harness.Root = rootGo.GetComponent<UIRoot>();
                harness.Coordinator = rootGo.GetComponent<RunUiCoordinator>();

                harness.Clock = new TimeClock();
                var controller = new UIController(harness.Layers, harness.Clock);
                SetField(harness.Root, "controller", controller);
                SetField(harness.Root, "runUiCoordinator", harness.Coordinator);
                SetField(harness.Coordinator, "uiRoot", harness.Root);

                var offeringGo = new GameObject("OfferingScreen", typeof(RectTransform));
                harness.owned.Add(offeringGo);
                var view = offeringGo.AddComponent<OfferingMenuView>();
                var offeringScreen = offeringGo.AddComponent<OfferingScreen>();
                offeringGo.SetActive(false);
                // Edit Mode does not run Awake on a component added to an inactive object,
                // and Awake is what points an unwired view at its own GameObject.
                SetField(view, "root", offeringGo);
                var signalBus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
                signalBus.Initialize();
                harness.owned.Add(signalBus);

                var pool = drawablePools
                    ? harness.CreateDrawablePool()
                    : ScriptableObject.CreateInstance<CompositeOfferingPool>();
                harness.owned.Add(pool);

                SetField(offeringScreen, "view", view);
                SetField(offeringScreen, "signalBus", signalBus);
                SetField(offeringScreen, "pool", pool);

                if (drawablePools)
                {
                    var hostGo = new GameObject("OfferingHost");
                    harness.owned.Add(hostGo);
                    var host = hostGo.AddComponent<OfferingHostBehaviour>();
                    host.Register<IHasHealth>(new FakeHasHealth());
                    SetField(offeringScreen, "recipientHost", host);
                }

                if (withElitePool)
                {
                    var elite = drawablePools
                        ? harness.CreateDrawablePool()
                        : ScriptableObject.CreateInstance<CompositeOfferingPool>();
                    harness.owned.Add(elite);
                    SetField(offeringScreen, "eliteRewardPool", elite);
                }

                if (withBossPool)
                {
                    var boss = drawablePools
                        ? harness.CreateDrawablePool()
                        : ScriptableObject.CreateInstance<CompositeOfferingPool>();
                    harness.owned.Add(boss);
                    SetField(offeringScreen, "bossRewardPool", boss);
                }

                SetField(harness.Root, "offeringScreen", offeringScreen);
                return harness;
            }

            public TimeClock Clock { get; set; }

            public void Destroy()
            {
                this.Clock?.Dispose();
                for (var i = this.owned.Count - 1; i >= 0; i--)
                {
                    if (this.owned[i] != null)
                    {
                        Object.DestroyImmediate(this.owned[i]);
                    }
                }
            }

            private CompositeOfferingPool CreateDrawablePool()
            {
                var offerings = new[]
                {
                    CreateOffering("A"),
                    CreateOffering("B"),
                    CreateOffering("C"),
                };
                foreach (var offering in offerings)
                {
                    this.owned.Add(offering);
                }

                var provider = ScriptableObject.CreateInstance<OfferingPool>();
                this.owned.Add(provider);
                SetField(provider, "offerings", offerings);

                var pool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
                SetField(pool, "providers", new ScriptableObject[] { provider });
                return pool;
            }

            private static OfferingDefinition CreateOffering(string displayName)
            {
                var offering = ScriptableObject.CreateInstance<OfferingDefinition>();
                offering.name = displayName;
                SetField(offering, "displayName", displayName);
                SetField(offering, "description", $"{displayName} description");
                SetField(offering, "effectType", OfferingEffectType.Heal);
                SetField(offering, "amount", 10f);
                return offering;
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

            private static void SetField(object target, string fieldName, object value)
            {
                target.GetType()
                    .GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.SetValue(target, value);
            }
        }

        private static void SetField(object target, string fieldName, object value)
        {
            target.GetType()
                .GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(target, value);
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; set; }
        }
    }
}
