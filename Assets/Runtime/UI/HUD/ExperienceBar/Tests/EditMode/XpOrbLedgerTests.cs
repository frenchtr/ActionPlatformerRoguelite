using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.ExperienceBar
{
    public class XpOrbLedgerTests
    {
        [Test]
        public void Desired_ScalesWithTheGrantUntilFive()
        {
            Assert.That(XpOrbLedger.Desired(10f, 100f), Is.EqualTo(1));
            Assert.That(XpOrbLedger.Desired(50f, 100f), Is.EqualTo(2));
            Assert.That(XpOrbLedger.Desired(100f, 100f), Is.EqualTo(3));
            Assert.That(XpOrbLedger.Desired(150f, 100f), Is.EqualTo(4));
            Assert.That(XpOrbLedger.Desired(250f, 100f), Is.EqualTo(5));
        }

        [Test]
        public void SpawnCount_StopsAtTheInFlightCap()
        {
            Assert.That(XpOrbLedger.SpawnCount(250f, 100f, inFlight: 0), Is.EqualTo(5));
            Assert.That(XpOrbLedger.SpawnCount(250f, 100f, inFlight: 4), Is.EqualTo(1));
            Assert.That(XpOrbLedger.SpawnCount(250f, 100f, inFlight: 5), Is.EqualTo(0));
        }

        [Test]
        public void SpawnCount_NonPositiveAmount_SpawnsNothing()
        {
            Assert.That(XpOrbLedger.SpawnCount(0f, 100f, 0), Is.EqualTo(0));
        }

        [Test]
        public void Scale_GrowsWithTheGrantAndStaysBounded()
        {
            var small = XpOrbLedger.Scale(10f, 100f);
            var large = XpOrbLedger.Scale(150f, 100f);

            Assert.That(small, Is.LessThan(large));
            Assert.That(small, Is.GreaterThanOrEqualTo(0.75f));
            Assert.That(large, Is.LessThanOrEqualTo(1.6f));
        }
    }

    public class XpOrbPathTests
    {
        [Test]
        public void Quadratic_HitsTheEndsAndBowsThroughTheControl()
        {
            var start = new Vector2(0f, 0f);
            var end = new Vector2(10f, 0f);
            var control = XpOrbPath.Control(start, end, 8f);

            Assert.That(XpOrbPath.Quadratic(start, control, end, 0f), Is.EqualTo(start));
            Assert.That(XpOrbPath.Quadratic(start, control, end, 1f), Is.EqualTo(end));

            var mid = XpOrbPath.Quadratic(start, control, end, 0.5f);
            Assert.That(mid.x, Is.EqualTo(5f).Within(0.001f));
            Assert.That(mid.y, Is.EqualTo(4f).Within(0.001f));
        }
    }
}
