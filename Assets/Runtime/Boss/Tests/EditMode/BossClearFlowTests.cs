using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class BossClearFlowTests
    {
        [Test]
        public void BossRoomCleared_DefersVictory_UntilOfferingTaken()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            using var flow = new BossClearFlow(bus, tracker, () =>
            {
                offered++;
                return true;
            });

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });

            Assert.That(offered, Is.EqualTo(1));
            Assert.That(flow.IsWaitingForOffering, Is.True);
            Assert.That(tracker.PendingBossVictory, Is.True);
            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(ended.Count, Is.EqualTo(0));

            bus.Publish(new OfferingTakenSignal { DisplayName = "Boss Gift" });

            Assert.That(flow.IsWaitingForOffering, Is.False);
            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Victory));
            Assert.That(ended[0].Summary.Build.Count, Is.EqualTo(1));
            Assert.That(ended[0].Summary.Build[0].Title, Is.EqualTo("Boss Gift"));
        }

        [Test]
        public void BossRoomCleared_WithoutOfferingUi_EndsVictoryImmediately()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(bus, tracker, pushBossOffering: null);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });

            Assert.That(flow.IsWaitingForOffering, Is.False);
            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Victory));
        }

        [Test]
        public void BossRoomCleared_WhenOfferingPushFails_EndsVictoryImmediatelyAndClearsWaiting()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(bus, tracker, () => false);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });

            Assert.That(flow.IsWaitingForOffering, Is.False);
            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Victory));

            tracker.ResetForNewRun(startTimeOverride: 10f);
            bus.Publish(new OfferingTakenSignal { DisplayName = "Shop Relic", Source = RunChoiceSource.Shop });
            bus.Publish(new OfferingTakenSignal { DisplayName = "Level Offering", Source = RunChoiceSource.Offering });

            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(ended.Count, Is.EqualTo(1));
        }

        [Test]
        public void OtherRoomCleared_DoesNotTriggerBossReward()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            using var flow = new BossClearFlow(bus, tracker, () =>
            {
                offered++;
                return true;
            });

            bus.Publish(new RoomClearedSignal { RoomId = "Elite" });

            Assert.That(offered, Is.EqualTo(0));
            Assert.That(flow.IsWaitingForOffering, Is.False);
            Assert.That(tracker.HasEnded, Is.False);
        }

        [Test]
        public void RunEnded_ResetsWaitingState_SoNextRunDoesNotTriggerSpuriousVictory()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(bus, tracker, () => true);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });
            Assert.That(flow.IsWaitingForOffering, Is.True);

            tracker.CompleteBossVictory();
            Assert.That(flow.IsWaitingForOffering, Is.False);
            Assert.That(ended.Count, Is.EqualTo(1));

            tracker.ResetForNewRun(startTimeOverride: 10f);
            bus.Publish(new OfferingTakenSignal { DisplayName = "Next Run Offering", Source = RunChoiceSource.Offering });

            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(ended.Count, Is.EqualTo(1));
        }

        [Test]
        public void BossRoomCleared_WhileWaitingForOffering_IgnoresShopPurchaseSignal()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(bus, tracker, () => true);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });
            Assert.That(flow.IsWaitingForOffering, Is.True);

            bus.Publish(new OfferingTakenSignal { DisplayName = "Shop Item", Source = RunChoiceSource.Shop });

            Assert.That(flow.IsWaitingForOffering, Is.True);
            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(ended.Count, Is.EqualTo(0));

            bus.Publish(new OfferingTakenSignal { DisplayName = "Boss Gift", Source = RunChoiceSource.Offering });

            Assert.That(flow.IsWaitingForOffering, Is.False);
            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Victory));
        }

        [Test]
        public void SecondRun_ShopPurchaseDoesNotEndRun_AndBossClearTriggersVictoryAgain()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(bus, tracker, () => false);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Victory));

            tracker.ResetForNewRun(startTimeOverride: 20f);
            bus.Publish(new OfferingTakenSignal { DisplayName = "Shop Relic", Source = RunChoiceSource.Shop });

            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(ended.Count, Is.EqualTo(1));

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });

            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended.Count, Is.EqualTo(2));
            Assert.That(ended[1].Outcome, Is.EqualTo(RunOutcome.Victory));
        }

        [Test]
        public void BossRoomCleared_WithCelebration_HoldsOfferingUntilCelebrated()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            using var flow = new BossClearFlow(
                bus,
                tracker,
                () =>
                {
                    offered++;
                    return true;
                },
                waitForDeathCelebration: true);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });

            Assert.That(offered, Is.EqualTo(0));
            Assert.That(flow.IsWaitingForCelebration, Is.True);
            Assert.That(flow.IsWaitingForOffering, Is.False);
            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(ended.Count, Is.EqualTo(0));

            bus.Publish(new BossDeathCelebratedSignal());

            Assert.That(offered, Is.EqualTo(1));
            Assert.That(flow.IsWaitingForCelebration, Is.False);
            Assert.That(flow.IsWaitingForOffering, Is.True);
            Assert.That(tracker.HasEnded, Is.False);

            bus.Publish(new OfferingTakenSignal { DisplayName = "Boss Gift" });

            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Victory));
        }

        [Test]
        public void BossRoomCleared_WithCelebration_FailedOfferingEndsOnlyAfterTheBeat()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(bus, tracker, () => false, waitForDeathCelebration: true);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });

            Assert.That(flow.IsWaitingForCelebration, Is.True);
            Assert.That(tracker.HasEnded, Is.False);

            bus.Publish(new BossDeathCelebratedSignal());

            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Victory));
        }

        [Test]
        public void DeathDuringCelebration_DoesNotEndAsVictory()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(bus, tracker, () => true, waitForDeathCelebration: true);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });
            Assert.That(flow.IsWaitingForCelebration, Is.True);

            tracker.EndRun(RunOutcome.Death);

            Assert.That(flow.IsWaitingForCelebration, Is.False);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Death));

            bus.Publish(new BossDeathCelebratedSignal());
            bus.Publish(new OfferingTakenSignal { DisplayName = "Late Gift", Source = RunChoiceSource.Offering });

            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Death));
        }

        [Test]
        public void BossRoomCleared_WithFanfare_HoldsOfferingUntilFanfareFinishes()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            using var flow = new BossClearFlow(
                bus,
                tracker,
                () =>
                {
                    offered++;
                    return true;
                },
                waitForDeathCelebration: true,
                waitForVictoryFanfare: true);
            var requests = 0;
            bus.Subscribe<BossVictoryFanfareRequestedSignal>(signal =>
            {
                requests++;
                signal.Request.Accept();
            });

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });

            Assert.That(offered, Is.EqualTo(0));
            Assert.That(flow.IsWaitingForCelebration, Is.True);
            Assert.That(requests, Is.EqualTo(0));

            bus.Publish(new BossDeathCelebratedSignal());

            Assert.That(requests, Is.EqualTo(1));
            Assert.That(offered, Is.EqualTo(0));
            Assert.That(flow.IsWaitingForCelebration, Is.False);
            Assert.That(flow.IsWaitingForFanfare, Is.True);
            Assert.That(flow.IsWaitingForOffering, Is.False);
            Assert.That(tracker.PendingBossVictory, Is.True);
            Assert.That(tracker.HasEnded, Is.False);

            bus.Publish(new BossVictoryFanfareFinishedSignal());

            Assert.That(offered, Is.EqualTo(1));
            Assert.That(flow.IsWaitingForFanfare, Is.False);
            Assert.That(flow.IsWaitingForOffering, Is.True);
            Assert.That(tracker.HasEnded, Is.False);

            bus.Publish(new OfferingTakenSignal { DisplayName = "Boss Gift" });

            Assert.That(tracker.HasEnded, Is.True);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Victory));
        }

        [Test]
        public void BossRoomCleared_WithFanfare_NoAcceptorOpensOffering()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            using var flow = new BossClearFlow(
                bus,
                tracker,
                () =>
                {
                    offered++;
                    return true;
                },
                waitForDeathCelebration: true,
                waitForVictoryFanfare: true);

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });
            bus.Publish(new BossDeathCelebratedSignal());

            Assert.That(offered, Is.EqualTo(1));
            Assert.That(flow.IsWaitingForFanfare, Is.False);
            Assert.That(flow.IsWaitingForOffering, Is.True);
            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(ended.Count, Is.EqualTo(0));
        }

        [Test]
        public void BossRoomCleared_WithFanfare_SyncFinishOpensOfferingOnce()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            using var flow = new BossClearFlow(
                bus,
                tracker,
                () =>
                {
                    offered++;
                    return true;
                },
                waitForDeathCelebration: true,
                waitForVictoryFanfare: true);
            bus.Subscribe<BossVictoryFanfareRequestedSignal>(signal =>
            {
                signal.Request.Accept();
                bus.Publish(new BossVictoryFanfareFinishedSignal());
            });

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });
            bus.Publish(new BossDeathCelebratedSignal());

            Assert.That(offered, Is.EqualTo(1));
            Assert.That(flow.IsWaitingForFanfare, Is.False);
            Assert.That(flow.IsWaitingForOffering, Is.True);
            Assert.That(tracker.HasEnded, Is.False);
        }

        [Test]
        public void DeathDuringFanfare_DoesNotEndAsVictory()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            using var flow = new BossClearFlow(
                bus,
                tracker,
                () => true,
                waitForDeathCelebration: true,
                waitForVictoryFanfare: true);
            bus.Subscribe<BossVictoryFanfareRequestedSignal>(signal => signal.Request.Accept());

            bus.Publish(new RoomClearedSignal { RoomId = BossClearFlow.DefaultRoomId });
            bus.Publish(new BossDeathCelebratedSignal());
            Assert.That(flow.IsWaitingForFanfare, Is.True);

            tracker.EndRun(RunOutcome.Death);

            Assert.That(flow.IsWaitingForFanfare, Is.False);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Death));

            bus.Publish(new BossVictoryFanfareFinishedSignal());
            bus.Publish(new OfferingTakenSignal { DisplayName = "Late Gift", Source = RunChoiceSource.Offering });

            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Outcome, Is.EqualTo(RunOutcome.Death));
        }

        [Test]
        public void RunEndTracker_IgnoresBossKill_WithoutNotify()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = 0;
            bus.Subscribe<RunEndedSignal>(_ => ended++);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);

            var bossGo = new GameObject("Boss");
            bossGo.AddComponent<BossMarker>();
            var bossHealth = FakeHasHealthComponent.Create(bus, 1f, bossGo);

            bus.Publish(new KilledSignal { Target = bossHealth });

            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(tracker.Kills, Is.EqualTo(0));
            Assert.That(ended, Is.EqualTo(0));

            Object.DestroyImmediate(bossGo);
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public FakeHasHealth(ISignalBus bus, float maximum)
            {
                this.Health = new global::TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health(this, bus, maximum);
                this.Health.Reset();
            }

            public IHealth Health { get; }
        }

        private sealed class FakeHasHealthComponent : MonoBehaviour, IHasHealth
        {
            public IHealth Health { get; private set; }

            public static FakeHasHealthComponent Create(ISignalBus bus, float maximum, GameObject host)
            {
                var behaviour = host.AddComponent<FakeHasHealthComponent>();
                behaviour.Health = new global::TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health(
                    behaviour, bus, maximum);
                behaviour.Health.Reset();
                return behaviour;
            }
        }

        private sealed class FakeHasExperience : IHasExperience
        {
            public FakeHasExperience(int level)
            {
                this.Experience = new FakeExperience(level);
            }

            public IExperience Experience { get; }
        }

        private sealed class FakeExperience : IExperience
        {
            public FakeExperience(int level) => this.Level = level;

            public int Level { get; }
            public IStat Current { get; } = new FakeStat(0f);
            public IStat Required { get; } = new FakeStat(100f);

            public void Gain(IExperienceSource source, float amount)
            {
            }

            public void Reset()
            {
            }
        }

        private sealed class FakeStat : IStat
        {
            public FakeStat(float value) => this.Value = value;

            public float Base { get; set; }
            public float Value { get; }
            public IReadOnlyList<StatModifier> Modifiers { get; } = System.Array.Empty<StatModifier>();
            public event System.Action Changed
            {
                add { }
                remove { }
            }

            public void AddModifier(StatModifier modifier)
            {
            }

            public bool RemoveModifier(StatModifier modifier) => false;

            public int RemoveModifiersFromSource(object source) => 0;

            public void ClearModifiers()
            {
            }

            public void Recalculate()
            {
            }
        }
    }
}
