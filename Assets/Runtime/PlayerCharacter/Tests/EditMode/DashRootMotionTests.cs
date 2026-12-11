using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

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

        [Test]
        public void TryCurveVelocityX_SpreadsTheCurveAcrossTheDashWindow()
        {
            var curve = new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.25f, 0.2f),
                new Keyframe(1f, 4f));

            var whole = DashRootMotion.TryCurveVelocityX(curve, 0f, 1f, 0.12f, facingSign: 1, 18f, 0.12f, out var velocityX);
            var early = DashRootMotion.TryCurveVelocityX(curve, 0f, 0.25f, 0.03f, facingSign: 1, 18f, 0.12f, out var earlyVelocity);

            Assert.That(whole, Is.True);
            Assert.That(velocityX, Is.EqualTo(18f).Within(0.0001f));
            Assert.That(early, Is.True);
            Assert.That(earlyVelocity, Is.EqualTo(18f * 0.2f / 4f * 0.12f / 0.03f).Within(0.0001f));
        }

        [Test]
        public void TryCurveVelocityX_MapsFacingSign()
        {
            var curve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 2f));

            Assert.That(DashRootMotion.TryCurveVelocityX(curve, 0f, 1f, 0.1f, 1, 10f, 0.2f, out var right), Is.True);
            Assert.That(DashRootMotion.TryCurveVelocityX(curve, 0f, 1f, 0.1f, -1, 10f, 0.2f, out var left), Is.True);
            Assert.That(left, Is.EqualTo(-right).Within(0.0001f));
            Assert.That(right, Is.GreaterThan(0f));
        }

        [Test]
        public void TryCurveVelocityX_FlatCurve_UsesTheConstantSpeed()
        {
            var curve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 0f));

            Assert.That(DashRootMotion.TryCurveVelocityX(curve, 0f, 1f, 0.02f, 1, 18f, 0.12f, out var velocityX), Is.False);
            Assert.That(velocityX, Is.EqualTo(0f));
            Assert.That(DashRootMotion.TryCurveVelocityX(null, 0f, 1f, 0.02f, 1, 18f, 0.12f, out _), Is.False);
        }

        [Test]
        public void TryCurveVelocityX_SettledSlice_StaysAtRest()
        {
            var curve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 3f), new Keyframe(1f, 3f));

            Assert.That(DashRootMotion.TryCurveVelocityX(curve, 0.5f, 1f, 0.06f, 1, 18f, 0.12f, out var velocityX), Is.True);
            Assert.That(velocityX, Is.EqualTo(0f).Within(0.0001f));
        }
    }
}
