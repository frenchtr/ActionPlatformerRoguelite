using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ActiveOfferings;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class ActiveOfferingsLayoutTests
    {
        [Test]
        public void SlotsPerRow_UsesIconStride()
        {
            Assert.That(ActiveOfferingsLayout.SlotsPerRow(240f, 36f, 4f), Is.EqualTo(6));
        }

        [Test]
        public void Place_WrapsToTheNextRow()
        {
            var placement = ActiveOfferingsLayout.Place(6, 6);

            Assert.That(placement.Row, Is.EqualTo(1));
            Assert.That(placement.Column, Is.EqualTo(0));
        }

        [Test]
        public void BandHeight_GrowsByARowWhenTheLineFills()
        {
            Assert.That(ActiveOfferingsLayout.BandHeight(0, 6, 36f, 4f), Is.EqualTo(0f));
            Assert.That(ActiveOfferingsLayout.BandHeight(6, 6, 36f, 4f), Is.EqualTo(36f));
            Assert.That(ActiveOfferingsLayout.BandHeight(7, 6, 36f, 4f), Is.EqualTo(76f));
        }
    }
}
