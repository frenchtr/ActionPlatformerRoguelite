using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class DefenseWindowMarkTests
    {
        private static readonly Vector3 Center = new(2f, 1f, 0f);
        private static readonly Vector3 Zone = new(4f, 1.5f, 1f);

        [Test]
        public void HalfSecondTell_WithFifthOfASecondWindow_StartsAtProgressZeroPointSix()
        {
            Assert.That(DefenseWindowMark.WindowStart(0.5f, 0.2f), Is.EqualTo(0.6f).Within(0.0001f));
        }

        [Test]
        public void WindowThatCoversTheTelegraph_StartsAtZero()
        {
            Assert.That(DefenseWindowMark.WindowStart(0.2f, 0.2f), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(DefenseWindowMark.WindowStart(0.2f, 0.5f), Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void WindowOfZero_IsOmitted()
        {
            var layout = DefenseWindowMark.Evaluate(Center, Zone, 0.55f, 0f, 0f, DefenseWindowMark.DefaultStripeThickness);

            Assert.That(layout.HasBand, Is.False);
            Assert.That(layout.HasWindup, Is.False);
            Assert.That(layout.HasWindow, Is.False);
        }

        [Test]
        public void SlashWindow_PutsAboutTwoThirdsOfTheStripeInCoolWhite()
        {
            var layout = DefenseWindowMark.Evaluate(
                Center,
                Zone,
                0.55f,
                0.35f,
                0f,
                DefenseWindowMark.DefaultStripeThickness);

            Assert.That(layout.WindowFraction, Is.EqualTo(0.35f / 0.55f).Within(0.0001f));
            Assert.That(layout.WindowFraction, Is.EqualTo(2f / 3f).Within(0.04f));
            Assert.That(layout.WindowSize.x / Zone.x, Is.EqualTo(layout.WindowFraction).Within(0.0001f));
        }

        [Test]
        public void MidWindup_ShrinksTheLeftPieceFromTheLeft_AndLeavesTheRightPiecePut()
        {
            var open = DefenseWindowMark.WindowStart(1f, 0.4f);
            var early = Evaluate(1f, 0.4f, 0f);
            var mid = Evaluate(1f, 0.4f, open * 0.5f);

            Assert.That(LeftEdge(mid.WindupCenter, mid.WindupSize), Is.GreaterThan(LeftEdge(early.WindupCenter, early.WindupSize)));
            Assert.That(RightEdge(mid.WindupCenter, mid.WindupSize), Is.EqualTo(RightEdge(early.WindupCenter, early.WindupSize)).Within(0.0001f));
            Assert.That(mid.WindowCenter.x, Is.EqualTo(early.WindowCenter.x).Within(0.0001f));
            Assert.That(mid.WindowSize.x, Is.EqualTo(early.WindowSize.x).Within(0.0001f));
            Assert.That(RightEdge(mid.WindowCenter, mid.WindowSize), Is.EqualTo(Center.x + Zone.x * 0.5f).Within(0.0001f));
        }

        [Test]
        public void WhenTheWindowOpens_TheWindupPieceIsGone()
        {
            var open = DefenseWindowMark.WindowStart(1f, 0.4f);
            var layout = Evaluate(1f, 0.4f, open);

            Assert.That(layout.HasWindup, Is.False);
            Assert.That(layout.HasWindow, Is.True);
            Assert.That(layout.InnerUsesWindowColor, Is.True);
        }

        [Test]
        public void StripeThickness_StaysTheSameWorldHeightOnATallerZone()
        {
            var shortZone = DefenseWindowMark.Evaluate(
                Center,
                new Vector3(4f, 1f, 1f),
                0.55f,
                0.35f,
                0f,
                DefenseWindowMark.DefaultStripeThickness);
            var tallZone = DefenseWindowMark.Evaluate(
                Center,
                new Vector3(4f, 6f, 1f),
                0.55f,
                0.35f,
                0f,
                DefenseWindowMark.DefaultStripeThickness);

            Assert.That(shortZone.StripeThickness, Is.EqualTo(DefenseWindowMark.DefaultStripeThickness).Within(0.0001f));
            Assert.That(tallZone.WindupSize.y, Is.EqualTo(shortZone.WindupSize.y).Within(0.0001f));
            Assert.That(tallZone.WindowSize.y, Is.EqualTo(shortZone.WindowSize.y).Within(0.0001f));
            Assert.That(tallZone.WindowCenter.y, Is.GreaterThan(shortZone.WindowCenter.y));
        }

        private static DefenseWindowMark.Layout Evaluate(float telegraphDuration, float windowDuration, float progress)
        {
            return DefenseWindowMark.Evaluate(
                Center,
                Zone,
                telegraphDuration,
                windowDuration,
                progress,
                DefenseWindowMark.DefaultStripeThickness);
        }

        private static float LeftEdge(Vector3 center, Vector3 size)
        {
            return center.x - size.x * 0.5f;
        }

        private static float RightEdge(Vector3 center, Vector3 size)
        {
            return center.x + size.x * 0.5f;
        }
    }
}
