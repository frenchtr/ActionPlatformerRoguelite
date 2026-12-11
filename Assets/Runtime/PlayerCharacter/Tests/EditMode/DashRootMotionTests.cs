using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class DashRootMotionTests
    {
        [Test]
        public void Scale_SpreadsAuthoredDistanceAcrossTheDashWindow()
        {
            const float distance = 2.4f;
            const float duration = 0.12f;
            const float speed = 18f;

            var scale = DashRootMotion.Scale(speed, duration, distance);
            var applied = DashRootMotion.TryVelocityX(distance, duration, facingSign: 1, scale, out var velocityX);

            Assert.That(applied, Is.True);
            Assert.That(velocityX, Is.EqualTo(speed).Within(0.0001f));
        }

        [Test]
        public void TryVelocityX_MapsLocalForwardThroughFacingSign()
        {
            var scale = DashRootMotion.Scale(10f, 0.2f, 2f);

            Assert.That(DashRootMotion.TryVelocityX(0.4f, 0.05f, facingSign: 1, scale, out var right), Is.True);
            Assert.That(DashRootMotion.TryVelocityX(0.4f, 0.05f, facingSign: -1, scale, out var left), Is.True);
            Assert.That(left, Is.EqualTo(-right).Within(0.0001f));
            Assert.That(right, Is.GreaterThan(0f));
        }

        [Test]
        public void TryVelocityX_ZeroDelta_UsesTheConstantSpeed()
        {
            var scale = DashRootMotion.Scale(18f, 0.12f, 2f);

            Assert.That(DashRootMotion.TryVelocityX(0f, 0.02f, facingSign: 1, scale, out var velocityX), Is.False);
            Assert.That(velocityX, Is.EqualTo(0f));
        }

        [Test]
        public void Scale_ZeroAuthoredDistance_DoesNotInventATrack()
        {
            Assert.That(DashRootMotion.Scale(18f, 0.12f, 0f), Is.EqualTo(0f));
            Assert.That(DashRootMotion.TryVelocityX(0.2f, 0.02f, facingSign: 1, scale: 0f, out _), Is.False);
        }
    }
}
