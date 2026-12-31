using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class EliteClearFlowTests
    {
        [Test]
        public void EliteRoomCleared_PushesOffering_DoesNotEndRun()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var ended = new List<RunEndedSignal>();
            bus.Subscribe<RunEndedSignal>(ended.Add);

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            using var flow = new EliteClearFlow(bus, tracker, () => offered++);

            bus.Publish(new RoomClearedSignal { RoomId = EliteEncounterDirector.DefaultRoomId });

            Assert.That(offered, Is.EqualTo(1));
            Assert.That(flow.IsWaitingForOffering, Is.True);
            Assert.That(flow.RewardGranted, Is.True);
            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(ended.Count, Is.EqualTo(0));

            bus.Publish(new BoonGrantedSignal
            {
                DisplayName = "Blood Oak",
                Source = RunChoiceSource.Offering,
            });
            bus.Publish(new OfferingResolvedSignal { GrantedBoon = true });

            Assert.That(flow.IsWaitingForOffering, Is.False);
            Assert.That(tracker.HasEnded, Is.False);
            Assert.That(ended.Count, Is.EqualTo(0));
            Assert.That(tracker.Build.Count, Is.EqualTo(1));
            Assert.That(tracker.Build[0].Title, Is.EqualTo("Blood Oak"));
        }

        [Test]
        public void NonEliteRoomCleared_IsIgnoredByEliteFlow()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            using var flow = new EliteClearFlow(bus, tracker, () => offered++);

            bus.Publish(new RoomClearedSignal { RoomId = "FirstArena" });

            Assert.That(offered, Is.EqualTo(0));
            Assert.That(flow.RewardGranted, Is.False);
            Assert.That(tracker.HasEnded, Is.False);
        }

        [Test]
        public void EliteRoomCleared_WithFanfare_WaitsUntilFanfareFinishes()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            using var flow = new EliteClearFlow(
                bus,
                tracker,
                () => offered++,
                waitForVictoryFanfare: true);
            bus.Subscribe<EliteVictoryFanfareRequestedSignal>(signal => signal.Request.Accept());

            bus.Publish(new RoomClearedSignal { RoomId = EliteEncounterDirector.DefaultRoomId });

            Assert.That(offered, Is.EqualTo(0));
            Assert.That(flow.IsWaitingForFanfare, Is.True);
            Assert.That(flow.IsWaitingForOffering, Is.False);
            Assert.That(flow.RewardGranted, Is.True);
            Assert.That(tracker.HasEnded, Is.False);

            bus.Publish(new EliteVictoryFanfareFinishedSignal());

            Assert.That(offered, Is.EqualTo(1));
            Assert.That(flow.IsWaitingForFanfare, Is.False);
            Assert.That(flow.IsWaitingForOffering, Is.True);

            bus.Publish(new EliteVictoryFanfareFinishedSignal());

            Assert.That(offered, Is.EqualTo(1));
        }

        [Test]
        public void EliteRoomCleared_WithFanfare_NoAcceptorPushesImmediately()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            using var flow = new EliteClearFlow(
                bus,
                tracker,
                () => offered++,
                waitForVictoryFanfare: true);

            bus.Publish(new RoomClearedSignal { RoomId = EliteEncounterDirector.DefaultRoomId });

            Assert.That(offered, Is.EqualTo(1));
            Assert.That(flow.IsWaitingForFanfare, Is.False);
            Assert.That(flow.IsWaitingForOffering, Is.True);
            Assert.That(flow.RewardGranted, Is.True);
            Assert.That(tracker.HasEnded, Is.False);
        }

        [Test]
        public void EliteRoomCleared_WithFanfare_SyncFinishPushesOnce()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            using var flow = new EliteClearFlow(
                bus,
                tracker,
                () => offered++,
                waitForVictoryFanfare: true);
            bus.Subscribe<EliteVictoryFanfareRequestedSignal>(signal =>
            {
                signal.Request.Accept();
                bus.Publish(new EliteVictoryFanfareFinishedSignal());
            });

            bus.Publish(new RoomClearedSignal { RoomId = EliteEncounterDirector.DefaultRoomId });

            Assert.That(offered, Is.EqualTo(1));
            Assert.That(flow.IsWaitingForFanfare, Is.False);
            Assert.That(flow.IsWaitingForOffering, Is.True);
            Assert.That(tracker.HasEnded, Is.False);
        }

        [Test]
        public void RunEndedDuringFanfare_DoesNotOpenTheOffering()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            using var flow = new EliteClearFlow(
                bus,
                tracker,
                () => offered++,
                waitForVictoryFanfare: true);
            bus.Subscribe<EliteVictoryFanfareRequestedSignal>(signal => signal.Request.Accept());

            bus.Publish(new RoomClearedSignal { RoomId = EliteEncounterDirector.DefaultRoomId });
            Assert.That(flow.IsWaitingForFanfare, Is.True);

            bus.Publish(new RunEndedSignal { Outcome = RunOutcome.Death });
            bus.Publish(new EliteVictoryFanfareFinishedSignal());

            Assert.That(offered, Is.EqualTo(0));
            Assert.That(flow.IsWaitingForFanfare, Is.False);
            Assert.That(flow.RewardGranted, Is.False);
            Assert.That(tracker.HasEnded, Is.False);
        }

        [Test]
        public void SecondEliteClear_PlaysFanfare_AndOffersAgain()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            var releases = 0;
            using var flow = new EliteClearFlow(
                bus,
                tracker,
                () => offered++,
                waitForVictoryFanfare: true);
            bus.Subscribe<EliteVictoryFanfareRequestedSignal>(signal => signal.Request.Accept());
            bus.Subscribe<ExitHoldReleasedSignal>(_ => releases++);

            bus.Publish(new RoomClearedSignal { RoomId = EliteEncounterDirector.DefaultRoomId });
            bus.Publish(new EliteVictoryFanfareFinishedSignal());
            Assert.That(offered, Is.EqualTo(1));
            Assert.That(releases, Is.EqualTo(1));

            bus.Publish(new RoomClearedSignal { RoomId = EliteEncounterDirector.DefaultRoomId });
            Assert.That(offered, Is.EqualTo(1), "A clear during the open draft does not push another.");
            Assert.That(releases, Is.EqualTo(2));

            bus.Publish(new OfferingResolvedSignal());
            bus.Publish(new RoomClearedSignal { RoomId = EliteEncounterDirector.DefaultRoomId });
            Assert.That(flow.IsWaitingForFanfare, Is.True);
            Assert.That(offered, Is.EqualTo(1));

            bus.Publish(new EliteVictoryFanfareFinishedSignal());
            Assert.That(offered, Is.EqualTo(2));
            Assert.That(flow.IsWaitingForFanfare, Is.False);
            Assert.That(flow.IsWaitingForOffering, Is.True);
            Assert.That(releases, Is.EqualTo(3));
            Assert.That(flow.RewardGranted, Is.True);
        }

        [Test]
        public void RunEnded_ResetsRewardSoNextEliteClearCanGrantAgain()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth(bus, 10f);
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();

            using var tracker = new RunEndTracker(player, new FakeHasExperience(1), bus, wallet, startTimeOverride: 0f);
            var offered = 0;
            using var flow = new EliteClearFlow(bus, tracker, () => offered++);

            bus.Publish(new RoomClearedSignal { RoomId = EliteEncounterDirector.DefaultRoomId });
            Assert.That(flow.RewardGranted, Is.True);

            bus.Publish(new RunEndedSignal { Outcome = RunOutcome.Victory });
            Assert.That(flow.RewardGranted, Is.False);

            bus.Publish(new RoomClearedSignal { RoomId = EliteEncounterDirector.DefaultRoomId });
            Assert.That(offered, Is.EqualTo(2));
            Assert.That(flow.RewardGranted, Is.True);
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public FakeHasHealth(ISignalBus bus, float maximum)
            {
                this.Health = new global::TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health(this, bus, maximum);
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
