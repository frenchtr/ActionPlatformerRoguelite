using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class DefenseWindowMarkTests
    {
        [Test]
        public void LinearStart_LateSlice_IsClockFractionBeforeImpact()
        {
            var found = DefenseWindowMark.TryGetLinearStart(0.5f, 0.2f, out var start);

            Assert.That(found, Is.True);
            Assert.That(start, Is.EqualTo(0.6f).Within(0.0001f));
        }

        [Test]
        public void LinearStart_WindowCoversTelegraph_IsZero()
        {
            var found = DefenseWindowMark.TryGetLinearStart(0.2f, 0.35f, out var start);

            Assert.That(found, Is.True);
            Assert.That(start, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void LinearStart_ZeroWindow_IsOmitted()
        {
            var found = DefenseWindowMark.TryGetLinearStart(0.5f, 0f, out var start);

            Assert.That(found, Is.False);
            Assert.That(start, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void Band_SlashClock_PutsMostOfTheStripeInTheWindow()
        {
            var found = DefenseWindowMark.TryGetLinearStart(0.55f, 0.35f, out var start);
            var band = DefenseWindowMark.Evaluate(0f, start, 0.16f, 1f);

            Assert.That(found, Is.True);
            Assert.That(band.HasWindup, Is.True);
            Assert.That(band.Window.LocalScale.x, Is.EqualTo(0.35f / 0.55f).Within(0.0001f));
            Assert.That(band.Windup.LocalScale.x + band.Window.LocalScale.x, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void Band_MidWindup_ShrinksFromTheLeft()
        {
            var band = DefenseWindowMark.Evaluate(0.3f, 0.6f, 0.16f, 1f);

            Assert.That(band.HasWindup, Is.True);
            Assert.That(band.Windup.LocalScale.x, Is.EqualTo(0.3f).Within(0.0001f));
            Assert.That(band.Windup.LocalPosition.x, Is.EqualTo(-0.05f).Within(0.0001f));
            Assert.That(band.Window.LocalScale.x, Is.EqualTo(0.4f).Within(0.0001f));
            Assert.That(band.Window.LocalPosition.x, Is.EqualTo(0.3f).Within(0.0001f));
        }

        [Test]
        public void Band_AtWindowOpen_DropsTheWindup()
        {
            var band = DefenseWindowMark.Evaluate(0.6f, 0.6f, 0.16f, 1f);

            Assert.That(band.HasWindup, Is.False);
            Assert.That(band.Window.LocalScale.x, Is.EqualTo(0.4f).Within(0.0001f));
        }

        [Test]
        public void Band_WindowCoversTelegraph_IsAFullStripe()
        {
            var band = DefenseWindowMark.Evaluate(0f, 0f, 0.16f, 1f);

            Assert.That(band.HasWindup, Is.False);
            Assert.That(band.Window.LocalScale.x, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(band.Window.LocalPosition.x, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void Band_Thickness_StaysConstantInWorldHeight()
        {
            var band = DefenseWindowMark.Evaluate(0f, 0.6f, 0.16f, 2f);

            Assert.That(band.Window.LocalScale.y, Is.EqualTo(0.08f).Within(0.0001f));
            Assert.That(band.Window.LocalPosition.y, Is.EqualTo(0.54f).Within(0.0001f));
            Assert.That(band.Windup.LocalScale.y, Is.EqualTo(band.Window.LocalScale.y).Within(0.0001f));
        }
    }
}
