using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public class RoomClearOutcomeTests
    {
        [Test]
        public void CombatRoomClear_LeavesGoldToKills_PlaysFanfare_DoesNotHoldExit_OpensHordeHand()
        {
            var outcome = RoomClearOutcomes.For(RoomClearKind.CombatRoom);

            Assert.That(outcome.Kind, Is.EqualTo(RoomClearKind.CombatRoom));
            Assert.That(outcome.GrantsFlatGold, Is.False);
            Assert.That(outcome.SuppressGoldReward, Is.False);
            Assert.That(outcome.SuppressClearFanfare, Is.False);
            Assert.That(outcome.HoldExit, Is.False);
            Assert.That(outcome.OfferingBeat, Is.EqualTo(RoomClearOfferingBeat.HordeHand));
            Assert.That(outcome.HasOfferingBeat, Is.True);
        }

        [Test]
        public void EventClear_PaysFlatGoldPurse_PlaysFanfare_DoesNotHoldExit_OpensNoOffering()
        {
            var outcome = RoomClearOutcomes.For(RoomClearKind.Event);

            Assert.That(outcome.Kind, Is.EqualTo(RoomClearKind.Event));
            Assert.That(outcome.GrantsFlatGold, Is.True);
            Assert.That(outcome.SuppressGoldReward, Is.False);
            Assert.That(outcome.SuppressClearFanfare, Is.False);
            Assert.That(outcome.HoldExit, Is.False);
            Assert.That(outcome.OfferingBeat, Is.EqualTo(RoomClearOfferingBeat.None));
        }

        [Test]
        public void EliteClear_SuppressesGenericFanfare_HoldsExit_OpensEliteDraft()
        {
            var outcome = RoomClearOutcomes.For(RoomClearKind.Elite);

            Assert.That(outcome.Kind, Is.EqualTo(RoomClearKind.Elite));
            Assert.That(outcome.GrantsFlatGold, Is.False);
            Assert.That(outcome.SuppressGoldReward, Is.False);
            Assert.That(outcome.SuppressClearFanfare, Is.True);
            Assert.That(outcome.HoldExit, Is.True);
            Assert.That(outcome.OfferingBeat, Is.EqualTo(RoomClearOfferingBeat.EliteDraft));
            Assert.That(outcome.HasOfferingBeat, Is.True);
        }

        [Test]
        public void BossClear_SuppressesGenericFanfare_DoesNotHoldExit_OpensBossReward()
        {
            var outcome = RoomClearOutcomes.For(RoomClearKind.Boss);

            Assert.That(outcome.Kind, Is.EqualTo(RoomClearKind.Boss));
            Assert.That(outcome.GrantsFlatGold, Is.False);
            Assert.That(outcome.SuppressGoldReward, Is.False);
            Assert.That(outcome.SuppressClearFanfare, Is.True);
            Assert.That(outcome.HoldExit, Is.False);
            Assert.That(outcome.OfferingBeat, Is.EqualTo(RoomClearOfferingBeat.BossReward));
            Assert.That(outcome.HasOfferingBeat, Is.True);
        }

        [Test]
        public void CombatRoomClear_PublishesCombatOutcomeFacts()
        {
            var signal = PublishClear(RoomClearKind.CombatRoom);

            Assert.That(signal.Outcome.Kind, Is.EqualTo(RoomClearKind.CombatRoom));
            Assert.That(signal.GrantFlatGold, Is.False);
            Assert.That(signal.SuppressGoldReward, Is.False);
            Assert.That(signal.SuppressClearFanfare, Is.False);
            Assert.That(signal.HoldExit, Is.False);
            Assert.That(signal.Outcome.OfferingBeat, Is.EqualTo(RoomClearOfferingBeat.HordeHand));
        }

        [Test]
        public void EliteClear_PublishesEliteOutcomeFacts()
        {
            var signal = PublishClear(RoomClearKind.Elite);

            Assert.That(signal.Outcome.Kind, Is.EqualTo(RoomClearKind.Elite));
            Assert.That(signal.GrantFlatGold, Is.False);
            Assert.That(signal.SuppressClearFanfare, Is.True);
            Assert.That(signal.HoldExit, Is.True);
            Assert.That(signal.Outcome.OfferingBeat, Is.EqualTo(RoomClearOfferingBeat.EliteDraft));
        }

        [Test]
        public void BossClear_PublishesBossOutcomeFacts()
        {
            var signal = PublishClear(RoomClearKind.Boss);

            Assert.That(signal.Outcome.Kind, Is.EqualTo(RoomClearKind.Boss));
            Assert.That(signal.GrantFlatGold, Is.False);
            Assert.That(signal.SuppressClearFanfare, Is.True);
            Assert.That(signal.HoldExit, Is.False);
            Assert.That(signal.Outcome.OfferingBeat, Is.EqualTo(RoomClearOfferingBeat.BossReward));
        }

        private static RoomClearedSignal PublishClear(RoomClearKind kind)
        {
            var bus = new SignalBus();
            var published = new List<RoomClearedSignal>();
            bus.Subscribe<RoomClearedSignal>(published.Add);
            var script = new FakeScript();
            var session = new EncounterSession(script);
            session.ClearKind = kind;
            session.Configure(bus, "ClearRoom");
            session.Wake();
            script.Cleared = true;

            session.Tick(0.16f);

            Assert.That(published, Has.Count.EqualTo(1));
            return published[0];
        }

        private sealed class FakeScript : IEncounterScript
        {
            public bool Cleared;

            public bool IsCleared => this.Cleared;

            public bool SuppressClearPublish => false;

            public void OnSessionArmed()
            {
            }

            public void Tick(float deltaTime)
            {
            }

            public void OnCombatantDied()
            {
            }

            public void OnPlayerEnteredRoom()
            {
            }
        }
    }
}
