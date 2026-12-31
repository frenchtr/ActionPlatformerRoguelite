using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.FloatingText;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.FloatingText
{
    public class FloatingTextStackTests
    {
        [Test]
        public void Offset_LanesStepToEitherSideOfTheCrown()
        {
            var step = new Vector2(80f, 0f);

            AssertOffset(FloatingTextStack.Offset(0, step), 0f, 0f);
            AssertOffset(FloatingTextStack.Offset(1, step), 80f, 0f);
            AssertOffset(FloatingTextStack.Offset(2, step), -80f, 0f);
            AssertOffset(FloatingTextStack.Offset(3, step), 160f, 0f);
        }

        [Test]
        public void Offset_AppliesVerticalStepPerLane()
        {
            var offset = FloatingTextStack.Offset(2, new Vector2(80f, 10f));

            AssertOffset(offset, -80f, 20f);
        }

        [Test]
        public void LowestFreeLane_ReusesAnOpenLaneAndSkipsOneStillOccupied()
        {
            Assert.That(FloatingTextStack.LowestFreeLane(new List<int>()), Is.EqualTo(0));
            Assert.That(FloatingTextStack.LowestFreeLane(new List<int> { 1, 2 }), Is.EqualTo(0));
            Assert.That(FloatingTextStack.LowestFreeLane(new List<int> { 0, 2 }), Is.EqualTo(1));
            Assert.That(FloatingTextStack.LowestFreeLane(null), Is.EqualTo(0));
        }

        private static void AssertOffset(Vector2 offset, float x, float y)
        {
            Assert.That(offset.x, Is.EqualTo(x).Within(0.001f));
            Assert.That(offset.y, Is.EqualTo(y).Within(0.001f));
        }
    }
}
