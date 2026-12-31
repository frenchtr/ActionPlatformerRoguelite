using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Conditions.ConditionTracker;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class ConditionTrackerViewTests
    {
        [Test]
        public void ElapsedFill_FullRemaining_IsEmpty()
        {
            Assert.AreEqual(0f, ConditionTrackerView.ElapsedFill(3f, 3f), 0.0001f);
        }

        [Test]
        public void ElapsedFill_HalfRemaining_IsHalfCovered()
        {
            Assert.AreEqual(0.5f, ConditionTrackerView.ElapsedFill(1.5f, 3f), 0.0001f);
        }

        [Test]
        public void ElapsedFill_NoRemaining_IsFullyCovered()
        {
            Assert.AreEqual(1f, ConditionTrackerView.ElapsedFill(0f, 3f), 0.0001f);
        }

        [Test]
        public void ElapsedFill_NonPositiveDuration_HasNoCover()
        {
            Assert.AreEqual(0f, ConditionTrackerView.ElapsedFill(1f, 0f), 0.0001f);
            Assert.AreEqual(0f, ConditionTrackerView.ElapsedFill(1f, -2f), 0.0001f);
        }

        [Test]
        public void ElapsedFill_RemainingAboveDuration_HasNoCover()
        {
            Assert.AreEqual(0f, ConditionTrackerView.ElapsedFill(4f, 3f), 0.0001f);
        }
    }
}
