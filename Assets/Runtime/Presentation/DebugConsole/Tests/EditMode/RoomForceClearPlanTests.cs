using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Tests.EditMode
{
    public class RoomForceClearPlanTests
    {
        [Test]
        public void Choose_SealedRoomsUseTheirEncounter_UnsealedRoomsAreSkipped()
        {
            Assert.That(
                RoomForceClearPlan.Choose(true, RoomType.Horde, false, true, false, false),
                Is.EqualTo(RoomForceClearPath.Horde));
            Assert.That(
                RoomForceClearPlan.Choose(true, RoomType.Elite, false, false, true, false),
                Is.EqualTo(RoomForceClearPath.Elite));
            Assert.That(
                RoomForceClearPlan.Choose(true, RoomType.Boss, false, false, false, true),
                Is.EqualTo(RoomForceClearPath.Boss));
            Assert.That(
                RoomForceClearPlan.Choose(true, RoomType.Event, true, false, false, false),
                Is.EqualTo(RoomForceClearPath.Event));

            Assert.That(
                RoomForceClearPlan.Choose(true, RoomType.Shop, false, true, false, false),
                Is.EqualTo(RoomForceClearPath.Skip));
            Assert.That(
                RoomForceClearPlan.Choose(true, RoomType.Rest, false, false, false, false),
                Is.EqualTo(RoomForceClearPath.Skip));
            Assert.That(
                RoomForceClearPlan.Choose(true, RoomType.Home, false, false, false, false),
                Is.EqualTo(RoomForceClearPath.Skip));
            Assert.That(
                RoomForceClearPlan.Choose(true, RoomType.Gate, false, false, false, false),
                Is.EqualTo(RoomForceClearPath.Skip));
            Assert.That(
                RoomForceClearPlan.Choose(true, RoomType.Crossroads, false, false, false, false),
                Is.EqualTo(RoomForceClearPath.Skip));
        }

        [Test]
        public void Choose_EventNpcWins_AndAMissingDirectorFallsBackToTheSignal()
        {
            Assert.That(
                RoomForceClearPlan.Choose(true, RoomType.Horde, true, true, true, true),
                Is.EqualTo(RoomForceClearPath.Event));
            Assert.That(
                RoomForceClearPlan.Choose(true, RoomType.Event, false, false, false, false),
                Is.EqualTo(RoomForceClearPath.Signal));
            Assert.That(
                RoomForceClearPlan.Choose(true, RoomType.Horde, false, false, false, false),
                Is.EqualTo(RoomForceClearPath.Signal));
            Assert.That(
                RoomForceClearPlan.Choose(false, default, false, true, false, false),
                Is.EqualTo(RoomForceClearPath.Horde));
            Assert.That(
                RoomForceClearPlan.Choose(false, default, false, false, false, false),
                Is.EqualTo(RoomForceClearPath.Signal));
        }
    }
}
