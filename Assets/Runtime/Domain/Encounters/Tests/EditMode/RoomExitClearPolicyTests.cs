using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Encounters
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
