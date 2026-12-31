using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class AttackIndicatorGrowthTests
    {
        private const float StartScale = 0.2f;

        [Test]
        public void Center_GrowsUniformlyFromMiddle()
        {
            AttackIndicatorGrowth.Evaluate(
                AttackIndicatorOrigin.Center,
                0f,
                StartScale,
                out var scale0,
                out var pos0);
            Assert.That(scale0, Is.EqualTo(Vector3.one * StartScale));
            Assert.That(pos0, Is.EqualTo(Vector3.zero));

            AttackIndicatorGrowth.Evaluate(
                AttackIndicatorOrigin.Center,
                1f,
                StartScale,
                out var scale1,
                out var pos1);
            Assert.That(scale1, Is.EqualTo(Vector3.one));
            Assert.That(pos1, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void Left_KeepsLeftEdgePinnedWhileGrowingRight()
        {
            AttackIndicatorGrowth.Evaluate(
                AttackIndicatorOrigin.Left,
                0.5f,
                StartScale,
                out var scale,
                out var pos);

            var t = Mathf.Lerp(StartScale, 1f, 0.5f);
            Assert.That(scale.x, Is.EqualTo(t).Within(0.0001f));
            Assert.That(scale.y, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(LeftEdge(pos.x, scale.x), Is.EqualTo(-0.5f).Within(0.0001f));
        }

        [Test]
        public void Right_KeepsRightEdgePinnedWhileGrowingLeft()
        {
            AttackIndicatorGrowth.Evaluate(
                AttackIndicatorOrigin.Right,
                0.5f,
                StartScale,
                out var scale,
                out var pos);

            Assert.That(RightEdge(pos.x, scale.x), Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void Bottom_KeepsBottomEdgePinned()
        {
            AttackIndicatorGrowth.Evaluate(
                AttackIndicatorOrigin.Bottom,
                0.25f,
                StartScale,
                out var scale,
                out var pos);

            Assert.That(BottomEdge(pos.y, scale.y), Is.EqualTo(-0.5f).Within(0.0001f));
        }

        [Test]
        public void FromHorizontalFacing_MapsSourceSide()
        {
            Assert.That(
                AttackIndicatorGrowth.FromHorizontalFacing(1),
                Is.EqualTo(AttackIndicatorOrigin.Left));
            Assert.That(
                AttackIndicatorGrowth.FromHorizontalFacing(-1),
                Is.EqualTo(AttackIndicatorOrigin.Right));
        }

        private static float LeftEdge(float posX, float scaleX) => posX - (scaleX * 0.5f);

        private static float RightEdge(float posX, float scaleX) => posX + (scaleX * 0.5f);

        private static float BottomEdge(float posY, float scaleY) => posY - (scaleY * 0.5f);
    }
}
