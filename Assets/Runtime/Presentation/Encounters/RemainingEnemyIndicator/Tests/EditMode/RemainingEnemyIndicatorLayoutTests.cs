using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.RemainingEnemyIndicator;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class RemainingEnemyIndicatorLayoutTests
    {
        private static readonly Vector2 CanvasSize = new(200f, 100f);

        [Test]
        public void Place_RightwardRay_HitsTheRightInsetAndPointsRight()
        {
            var placement = RemainingEnemyIndicatorLayout.Place(new Vector2(400f, 0f), CanvasSize, 24f);

            Assert.IsTrue(placement.HasPlacement);
            Assert.AreEqual(76f, placement.AnchoredPosition.x, 0.001f);
            Assert.AreEqual(0f, placement.AnchoredPosition.y, 0.001f);
            Assert.AreEqual(-90f, placement.RotationZ, 0.001f);
        }

        [Test]
        public void Place_UpwardRay_HitsTheTopInsetAndKeepsLocalUp()
        {
            var placement = RemainingEnemyIndicatorLayout.Place(new Vector2(0f, 400f), CanvasSize, 24f);

            Assert.IsTrue(placement.HasPlacement);
            Assert.AreEqual(0f, placement.AnchoredPosition.x, 0.001f);
            Assert.AreEqual(26f, placement.AnchoredPosition.y, 0.001f);
            Assert.AreEqual(0f, placement.RotationZ, 0.001f);
        }

        [Test]
        public void Place_DiagonalRay_HitsTheFirstInsetEdge()
        {
            var placement = RemainingEnemyIndicatorLayout.Place(new Vector2(90f, 80f), CanvasSize, 10f);

            Assert.IsTrue(placement.HasPlacement);
            Assert.AreEqual(45f, placement.AnchoredPosition.x, 0.001f);
            Assert.AreEqual(40f, placement.AnchoredPosition.y, 0.001f);
            Assert.AreEqual(-Mathf.Atan2(90f, 80f) * Mathf.Rad2Deg, placement.RotationZ, 0.001f);
        }

        [Test]
        public void Place_ZeroDirection_DoesNotPlace()
        {
            var placement = RemainingEnemyIndicatorLayout.Place(Vector2.zero, CanvasSize, 24f);

            Assert.IsFalse(placement.HasPlacement);
        }

        [Test]
        public void InwardOffset_Up_SitsBelowTheArrow()
        {
            var offset = RemainingEnemyIndicatorLayout.InwardOffset(0f, 40f);

            Assert.AreEqual(0f, offset.x, 0.001f);
            Assert.AreEqual(-40f, offset.y, 0.001f);
        }

        [Test]
        public void InwardOffset_Left_SitsToTheRightOfTheArrow()
        {
            var offset = RemainingEnemyIndicatorLayout.InwardOffset(90f, 40f);

            Assert.AreEqual(40f, offset.x, 0.001f);
            Assert.AreEqual(0f, offset.y, 0.001f);
        }

        [Test]
        public void InwardOffset_Right_SitsToTheLeftOfTheArrow()
        {
            var offset = RemainingEnemyIndicatorLayout.InwardOffset(-90f, 40f);

            Assert.AreEqual(-40f, offset.x, 0.001f);
            Assert.AreEqual(0f, offset.y, 0.001f);
        }

        [Test]
        public void BadgeAnchoredPosition_Up_KeepsTheAuthoredPose()
        {
            var position = RemainingEnemyIndicatorLayout.BadgeAnchoredPosition(
                new Vector2(0f, 4f),
                new Vector2(0f, -32f),
                0f,
                20f);

            Assert.AreEqual(0f, position.x, 0.001f);
            Assert.AreEqual(-48f, position.y, 0.001f);
        }

        [Test]
        public void BadgeAnchoredPosition_Left_MatchesTheBaseCenterHeight()
        {
            var position = RemainingEnemyIndicatorLayout.BadgeAnchoredPosition(
                new Vector2(0f, 4f),
                new Vector2(0f, -32f),
                90f,
                20f);

            Assert.AreEqual(52f, position.x, 0.001f);
            Assert.AreEqual(4f, position.y, 0.001f);
        }

        [Test]
        public void BadgeAnchoredPosition_Right_MatchesTheBaseCenterHeight()
        {
            var position = RemainingEnemyIndicatorLayout.BadgeAnchoredPosition(
                new Vector2(0f, 4f),
                new Vector2(0f, -32f),
                -90f,
                20f);

            Assert.AreEqual(-52f, position.x, 0.001f);
            Assert.AreEqual(4f, position.y, 0.001f);
        }
    }
}
