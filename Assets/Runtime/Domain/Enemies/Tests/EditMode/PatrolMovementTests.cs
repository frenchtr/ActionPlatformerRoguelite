using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.Tests.EditMode
{
    public class PatrolMovementTests
    {
        [Test]
        public void Tick_PastRightBound_FacesLeft()
        {
            var patrol = new PatrolMovement(initialFacingSign: 1);

            patrol.Tick(positionX: 4f, originX: 0f, halfWidth: 3f);

            Assert.That(patrol.FacingSign, Is.EqualTo(-1));
        }

        [Test]
        public void Tick_PastLeftBound_FacesRight()
        {
            var patrol = new PatrolMovement(initialFacingSign: -1);

            patrol.Tick(positionX: -4f, originX: 0f, halfWidth: 3f);

            Assert.That(patrol.FacingSign, Is.EqualTo(1));
        }

        [Test]
        public void Tick_InsideBounds_KeepsFacing()
        {
            var patrol = new PatrolMovement(initialFacingSign: 1);

            patrol.Tick(positionX: 1f, originX: 0f, halfWidth: 3f);

            Assert.That(patrol.FacingSign, Is.EqualTo(1));
        }
    }
}
