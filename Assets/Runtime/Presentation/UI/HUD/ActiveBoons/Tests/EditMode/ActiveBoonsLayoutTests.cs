using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.ActiveBoons;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class ActiveBoonsLayoutTests
    {
        [Test]
        public void SlotsPerRow_UsesIconStride()
        {
            Assert.That(ActiveBoonsLayout.SlotsPerRow(240f, 36f, 4f), Is.EqualTo(6));
        }

        [Test]
        public void Place_WrapsToTheNextRow()
        {
            var placement = ActiveBoonsLayout.Place(6, 6);

            Assert.That(placement.Row, Is.EqualTo(1));
            Assert.That(placement.Column, Is.EqualTo(0));
        }

        [Test]
        public void BandHeight_GrowsByARowWhenTheLineFills()
        {
            Assert.That(ActiveBoonsLayout.BandHeight(0, 6, 36f, 4f), Is.EqualTo(0f));
            Assert.That(ActiveBoonsLayout.BandHeight(6, 6, 36f, 4f), Is.EqualTo(36f));
            Assert.That(ActiveBoonsLayout.BandHeight(7, 6, 36f, 4f), Is.EqualTo(76f));
        }
    }
}
