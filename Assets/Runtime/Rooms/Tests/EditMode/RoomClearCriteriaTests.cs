using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Rooms
{
    public class RoomClearCriteriaTests
    {
        [Test]
        public void AutoClear_ActivatesAsMet()
        {
            using var criteria = new AutoClearCriteria();
            var met = 0;
            criteria.Met += () => met++;

            criteria.Activate();

            Assert.That(criteria.IsMet, Is.True);
            Assert.That(met, Is.EqualTo(1));
        }

        [Test]
        public void KillTargets_WaitsForAllRegisteredTargets()
        {
            using var criteria = new KillTargetsClearCriteria();
            var met = 0;
            criteria.Met += () => met++;

            var a = new object();
            var b = new object();
            criteria.Register(a);
            criteria.Register(b);
            criteria.Activate();

            Assert.That(criteria.IsMet, Is.False);

            criteria.ReportDead(a);
            Assert.That(criteria.IsMet, Is.False);

            criteria.ReportDead(b);
            Assert.That(criteria.IsMet, Is.True);
            Assert.That(met, Is.EqualTo(1));
        }

        [Test]
        public void KillTargets_EmptyRoster_ClearsOnActivate()
        {
            using var criteria = new KillTargetsClearCriteria();
            criteria.Activate();
            Assert.That(criteria.IsMet, Is.True);
        }

        [Test]
        public void EventClear_ResolvesManually()
        {
            using var criteria = new EventClearCriteria();
            criteria.Activate();
            Assert.That(criteria.IsMet, Is.False);

            criteria.Resolve();
            Assert.That(criteria.IsMet, Is.True);
        }

        [Test]
        public void Factory_AllRoomTypesHaveForwardExit()
        {
            Assert.That(RoomClearCriteriaFactory.HasForwardExit(RoomType.Boss), Is.True);
            Assert.That(RoomClearCriteriaFactory.HasForwardExit(RoomType.Horde), Is.True);
            Assert.That(RoomClearCriteriaFactory.HasForwardExit(RoomType.Shop), Is.True);
        }

        [Test]
        public void Factory_CreatesExpectedCriteriaTypes()
        {
            using var shop = RoomClearCriteriaFactory.Create(RoomType.Shop);
            using var gap = RoomClearCriteriaFactory.Create(RoomType.Gap);
            using var horde = RoomClearCriteriaFactory.Create(RoomType.Horde);
            using var evt = RoomClearCriteriaFactory.Create(RoomType.Event);

            Assert.That(shop, Is.TypeOf<AutoClearCriteria>());
            Assert.That(gap, Is.TypeOf<AutoClearCriteria>());
            Assert.That(horde, Is.TypeOf<KillTargetsClearCriteria>());
            Assert.That(evt, Is.TypeOf<EventClearCriteria>());
        }
    }
}
