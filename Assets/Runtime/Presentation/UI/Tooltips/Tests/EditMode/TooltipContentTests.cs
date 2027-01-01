using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Tooltips;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Tooltips
{
    public sealed class TooltipContentTests
    {
        [Test]
        public void Constructor_ClampsRankToAtLeastOne()
        {
            var content = new TooltipContent(null, "Iron Skin", true, BoonRarity.Rare, 0, 3, "Held");

            Assert.That(content.Rank, Is.EqualTo(1));
            Assert.That(content.Title, Is.EqualTo("Iron Skin"));
            Assert.That(content.Description, Is.EqualTo("Held"));
        }
    }
}
