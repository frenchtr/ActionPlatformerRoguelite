using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons.ActiveBoons;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public sealed class ActiveBoonsInspectNavigationTests
    {
        [Test]
        public void Move_StopsAtTheEnds_AndStepsDownARow()
        {
            Assert.That(ActiveBoonsInspectNavigation.Move(0, 7, 6, -1, 0), Is.EqualTo(0));
            Assert.That(ActiveBoonsInspectNavigation.Move(0, 7, 6, 1, 0), Is.EqualTo(1));
            Assert.That(ActiveBoonsInspectNavigation.Move(5, 7, 6, 1, 0), Is.EqualTo(5));
            Assert.That(ActiveBoonsInspectNavigation.Move(0, 7, 6, 0, -1), Is.EqualTo(6));
            Assert.That(ActiveBoonsInspectNavigation.Move(6, 7, 6, 0, 1), Is.EqualTo(0));
            Assert.That(ActiveBoonsInspectNavigation.Move(6, 7, 6, 0, -1), Is.EqualTo(6));
            Assert.That(ActiveBoonsInspectNavigation.Move(6, 7, 6, 1, 0), Is.EqualTo(6));
        }
    }
}
