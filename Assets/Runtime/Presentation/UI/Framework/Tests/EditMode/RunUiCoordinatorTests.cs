using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Offerings;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Framework
{
    public class RunUiCoordinatorTests
    {
        [Test]
        public void EarnHand_LevelUp_DoesNotOpenOverlay_AndRaisesPendingCount()
        {
            var harness = Harness.Create();
            IOfferings offerings = harness.Coordinator;
            var changed = 0;
            offerings.PendingLevelUpCountChanged += () => changed++;

            offerings.EarnHand(OfferingHandKind.LevelUp);

            Assert.AreEqual(1, offerings.PendingLevelUpCount);
            Assert.IsFalse(offerings.IsHandOpen);
            Assert.AreEqual(0, harness.Root.Controller.OverlayCount);
            Assert.GreaterOrEqual(changed, 1);

            harness.Destroy();
        }

        [Test]
        public void OpenNextLevelUp_KeepsTheLevelUpUntilTheOfferingCloses()
        {
            var harness = Harness.Create();
            IOfferings offerings = harness.Coordinator;
            offerings.EarnHand(OfferingHandKind.LevelUp);

            Assert.IsTrue(offerings.OpenNextLevelUp());
            Assert.IsTrue(offerings.IsHandOpen);
            Assert.AreEqual(1, offerings.PendingLevelUpCount);
            Assert.AreEqual(1, harness.Root.Controller.OverlayCount);
            Assert.IsFalse(harness.Root.CanOpenOfferingWindow);

            harness.Root.Controller.PopOverlay();
            offerings.NotifyHandClosed();
            Assert.IsFalse(offerings.IsHandOpen);
            Assert.AreEqual(0, harness.Root.Controller.OverlayCount);
            Assert.AreEqual(0, offerings.PendingLevelUpCount);

            harness.Destroy();
        }

        [Test]
        public void OpenNextLevelUp_WhenDrawFails_KeepsPendingAndDoesNotMarkOpen()
        {
            var harness = Harness.Create(drawablePools: false);
            IOfferings offerings = harness.Coordinator;
            offerings.EarnHand(OfferingHandKind.LevelUp);

            Assert.IsFalse(offerings.OpenNextLevelUp());
            Assert.IsFalse(offerings.IsHandOpen);
            Assert.AreEqual(1, offerings.PendingLevelUpCount);
            Assert.AreEqual(0, harness.Root.Controller.OverlayCount);

            harness.Destroy();
        }

        [Test]
        public void OpenNextLevelUp_ClearsStaleOpenFlag_WhenOverlayAlreadyGone()
        {
            var harness = Harness.Create();
            IOfferings offerings = harness.Coordinator;
            offerings.EarnHand(OfferingHandKind.LevelUp);
            Assert.IsTrue(offerings.OpenNextLevelUp());

            harness.Root.Controller.PopOverlay();
            offerings.EarnHand(OfferingHandKind.LevelUp);
            Assert.IsTrue(offerings.OpenNextLevelUp());
            Assert.IsTrue(offerings.IsHandOpen);
            Assert.AreEqual(1, harness.Root.Controller.OverlayCount);

            harness.Destroy();
        }

        [Test]
        public void EarnHand_Elite_WhenIdle_OpensImmediately()
        {
            var harness = Harness.Create(withElitePool: true);
            IOfferings offerings = harness.Coordinator;

            Assert.IsTrue(offerings.EarnHand(OfferingHandKind.Elite));
            Assert.IsTrue(offerings.IsHandOpen);
            Assert.AreEqual(0, offerings.PendingLevelUpCount);
            Assert.AreEqual(1, harness.Root.Controller.OverlayCount);

            harness.Destroy();
        }

        [Test]
        public void EarnHand_Horde_WhenIdle_OpensImmediately()
        {
            var harness = Harness.Create();
            IOfferings offerings = harness.Coordinator;

            Assert.IsTrue(offerings.EarnHand(OfferingHandKind.Horde));
            Assert.IsTrue(offerings.IsHandOpen);
            Assert.AreEqual(0, offerings.PendingLevelUpCount);
            Assert.AreEqual(1, harness.Root.Controller.OverlayCount);

            harness.Destroy();
        }

        [Test]
        public void EarnHand_Horde_AfterLevelUp_LeavesTheLevelUpPending()
        {
            var harness = Harness.Create();
            IOfferings offerings = harness.Coordinator;
            offerings.EarnHand(OfferingHandKind.LevelUp);

            Assert.IsTrue(offerings.EarnHand(OfferingHandKind.Horde));
            Assert.IsTrue(offerings.IsHandOpen);
            Assert.AreEqual(1, offerings.PendingLevelUpCount);
            Assert.AreEqual(1, harness.Root.Controller.OverlayCount);

            harness.Destroy();
        }

        [Test]
        public void EarnHand_Boss_WhileLevelUpOpen_WaitsThenOpensOnClose()
        {
            var harness = Harness.Create(withBossPool: true);
            IOfferings offerings = harness.Coordinator;
            offerings.EarnHand(OfferingHandKind.LevelUp);
            Assert.IsTrue(offerings.OpenNextLevelUp());

            Assert.IsFalse(offerings.EarnHand(OfferingHandKind.Boss));
            Assert.IsTrue(offerings.IsHandOpen);

            harness.Root.Controller.PopOverlay();
            offerings.NotifyHandClosed();

            Assert.IsTrue(offerings.IsHandOpen);
            Assert.AreEqual(1, harness.Root.Controller.OverlayCount);
            Assert.AreEqual(0, offerings.PendingLevelUpCount);

            harness.Destroy();
        }

        [Test]
        public void NotifyHandClosed_PrefersBossOverLevelUp()
        {
            var harness = Harness.Create(withBossPool: true);
            IOfferings offerings = harness.Coordinator;
            offerings.EarnHand(OfferingHandKind.LevelUp);
            offerings.EarnHand(OfferingHandKind.LevelUp);
            Assert.IsTrue(offerings.OpenNextLevelUp());
            Assert.AreEqual(2, offerings.PendingLevelUpCount);
            Assert.IsFalse(offerings.EarnHand(OfferingHandKind.Boss));

            harness.Root.Controller.PopOverlay();
            offerings.NotifyHandClosed();

            Assert.IsTrue(offerings.IsHandOpen);
            Assert.AreEqual(1, offerings.PendingLevelUpCount);

            harness.Destroy();
        }

        [Test]
        public void ClearForNewRun_DropsQueueAndOpenFlag()
        {
            var harness = Harness.Create();
            IOfferings offerings = harness.Coordinator;
            offerings.EarnHand(OfferingHandKind.LevelUp);
            offerings.EarnHand(OfferingHandKind.LevelUp);
            Assert.IsTrue(offerings.OpenNextLevelUp());

            var changed = 0;
            offerings.PendingLevelUpCountChanged += () => changed++;
            harness.Coordinator.ClearForNewRun();

            Assert.AreEqual(0, offerings.PendingLevelUpCount);
            Assert.IsFalse(offerings.IsHandOpen);
            Assert.GreaterOrEqual(changed, 1);

            harness.Destroy();
        }

        [Test]
        public void RunEnded_ClearsPendingLevelUpQueue()
        {
            var harness = Harness.Create();
            IOfferings offerings = harness.Coordinator;
            var bus = new TravisRFrench.Signals.SignalBus();
            SetField(harness.Coordinator, "bus", bus);

            var onRunEnded = typeof(RunUiCoordinator).GetMethod(
                "OnRunEnded",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(onRunEnded);
            bus.Subscribe<TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.RunEndedSignal>(
                signal => onRunEnded.Invoke(harness.Coordinator, new object[] { signal }));

            offerings.EarnHand(OfferingHandKind.LevelUp);
            offerings.EarnHand(OfferingHandKind.LevelUp);
            Assert.AreEqual(2, offerings.PendingLevelUpCount);

            bus.Publish(new TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.RunEndedSignal
            {
                Outcome = TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.RunOutcome.Death,
            });

            Assert.AreEqual(0, offerings.PendingLevelUpCount);
            Assert.IsFalse(offerings.IsHandOpen);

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
                var rewards = ScriptableObject.CreateInstance<RewardService>();
                harness.owned.Add(rewards);
                SetField(rewards, "signalBus", signalBus);
                SetField(offeringScreen, "rewardService", rewards);

                if (drawablePools)
                {
                    var hostGo = new GameObject("OfferingHost");
                    harness.owned.Add(hostGo);
                    var host = hostGo.AddComponent<RunHostBehaviour>();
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

            private static HealOffering CreateOffering(string displayName)
            {
                var offering = ScriptableObject.CreateInstance<HealOffering>();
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
