using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Environments;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Environments.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Environments;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Environments.Tests.EditMode
{
    public class HomeWestDoorTests
    {
        [Test]
        public void PassedThrough_WhenCrossingTheDoorPlane()
        {
            Assert.That(HomeWestDoor.PassedThrough(entryX: -52f, exitX: -48f, doorX: -50f), Is.True);
            Assert.That(HomeWestDoor.PassedThrough(entryX: -48f, exitX: -52f, doorX: -50f), Is.True);
        }

        [Test]
        public void PassedThrough_FalseWhenLeavingTheSameSide()
        {
            Assert.That(HomeWestDoor.PassedThrough(entryX: -52f, exitX: -53f, doorX: -50f), Is.False);
            Assert.That(HomeWestDoor.PassedThrough(entryX: -50f, exitX: -48f, doorX: -50f), Is.False);
        }
    }
}
