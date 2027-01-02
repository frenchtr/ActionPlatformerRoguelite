using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Horde;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class HordeClearFlowTests
    {
        [Test]
        public void TeachingHordeCleared_PushesHordeHand_DoesNotEndRun()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            using var flow = new HordeClearFlow(bus, tracker, () => offered++);

            bus.Publish(HordeClear("TeachingHorde"));

            Assert.That(offered, Is.EqualTo(1));
            Assert.That(flow.IsWaitingForOffering, Is.True);
            Assert.That(flow.RewardGranted, Is.True);
            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(ended.Count, Is.EqualTo(0));

            bus.Publish(new BoonGrantedSignal
            {
                DisplayName = "Keen Edge",
                Source = RunChoiceSource.Offering,
            });
            bus.Publish(new OfferingResolvedSignal { GrantedBoon = true });

            Assert.That(flow.IsWaitingForOffering, Is.False);
            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(ended.Count, Is.EqualTo(0));
            Assert.That(tracker.Build.Count, Is.EqualTo(1));
            Assert.That(tracker.Build[0].Title, Is.EqualTo("Keen Edge"));
        }

        [Test]
        public void EliteRoomCleared_IsIgnoredByHordeFlow()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            using var flow = new HordeClearFlow(bus, tracker, () => offered++);

            bus.Publish(new RoomClearedSignal
            {
                RoomId = "Elite",
                Outcome = RoomClearOutcomes.For(RoomClearKind.Elite),
            });

            Assert.That(offered, Is.EqualTo(0));
            Assert.That(flow.RewardGranted, Is.False);
            Assert.That(tracker.HasEnded, Is.False);
        }

        [Test]
        public void SecondHordeClear_OffersAgain_AfterTheHandResolves()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            using var flow = new HordeClearFlow(bus, tracker, () => offered++);

            bus.Publish(HordeClear("TeachingHorde"));
            Assert.That(offered, Is.EqualTo(1));

            bus.Publish(HordeClear("Horde_01"));
            Assert.That(offered, Is.EqualTo(1), "A clear during the open Hand does not push another.");

            bus.Publish(new OfferingResolvedSignal());
            bus.Publish(HordeClear("Horde_01"));
            Assert.That(offered, Is.EqualTo(2));
            Assert.That(flow.IsWaitingForOffering, Is.True);
        }

        [Test]
        public void RunEnded_ResetsRewardSoNextHordeClearCanGrantAgain()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            using var flow = new HordeClearFlow(bus, tracker, () => offered++);

            bus.Publish(HordeClear("TeachingHorde"));
            Assert.That(flow.RewardGranted, Is.True);

            bus.Publish(new RunEndedSignal { Outcome = RunOutcome.Victory });
            Assert.That(flow.RewardGranted, Is.False);

            bus.Publish(HordeClear("TeachingHorde"));
            Assert.That(offered, Is.EqualTo(2));
            Assert.That(flow.RewardGranted, Is.True);
        }

        private static RoomClearedSignal HordeClear(string roomId)
        {
            return new RoomClearedSignal
            {
                RoomId = roomId,
                Outcome = RoomClearOutcomes.For(RoomClearKind.CombatRoom),
            };
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public FakeHasHealth(ISignalBus bus, float maximum)
            {
                this.Health = new Health(this, bus, maximum);
                this.Health.Reset();
            }

            public IHealth Health { get; }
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
