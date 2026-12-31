using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Conditions.ConditionTracker;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class ConditionTrackerLayoutTests
    {
        [Test]
        public void Place_IndexZero_StaysOnTheOuterEdgeOfTheFirstRow()
        {
            var placement = ConditionTrackerLayout.Place(0, 3);

            Assert.AreEqual(0, placement.Row);
            Assert.AreEqual(0, placement.ColumnFromOuter);
        }

        [Test]
        public void Place_IndexEqualToSlotsPerRow_StartsTheNextRowAtTheOuterEdge()
        {
            var placement = ConditionTrackerLayout.Place(3, 3);

            Assert.AreEqual(1, placement.Row);
            Assert.AreEqual(0, placement.ColumnFromOuter);
        }

        [Test]
        public void SlotsPerRow_HalfHealthBar_FitsSixIcons()
        {
            var slots = ConditionTrackerLayout.SlotsPerRow(240f, 36f, 4f);

            Assert.AreEqual(6, slots);
        }
    }
}
