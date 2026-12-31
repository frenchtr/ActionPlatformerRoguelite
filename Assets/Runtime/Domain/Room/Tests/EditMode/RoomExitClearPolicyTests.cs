using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Room;
using TravisRFrench.ActionPlatformerRoguelite.Content.Room;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Room;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Room;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Room
{
    public sealed class RoomExitClearPolicyTests
    {
        [Test]
        public void RequiresClear_EventAndCombatStaySealed_ShopAndRestDoNot()
        {
            Assert.That(RoomExitClearPolicy.RequiresClear(RoomType.Event), Is.True);
            Assert.That(RoomExitClearPolicy.RequiresClear(RoomType.Horde), Is.True);
            Assert.That(RoomExitClearPolicy.RequiresClear(RoomType.Elite), Is.True);
            Assert.That(RoomExitClearPolicy.RequiresClear(RoomType.Boss), Is.True);
            Assert.That(RoomExitClearPolicy.RequiresClear(RoomType.Shop), Is.False);
            Assert.That(RoomExitClearPolicy.RequiresClear(RoomType.Rest), Is.False);
        }
    }
}
