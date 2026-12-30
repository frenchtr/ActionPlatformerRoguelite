using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Playtest;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Playtest
{
    public sealed class BotModalPolicyTests
    {
        [Test]
        public void OfferingPick_ChoosesFirstCard()
        {
            Assert.That(BotModalPolicy.OfferingPick(3), Is.EqualTo(0));
            Assert.That(BotModalPolicy.OfferingPick(0), Is.EqualTo(-1));
        }

        [Test]
        public void FirstAffordable_SkipsSoldAndTooExpensive()
        {
            var items = new List<BotShopItem>
            {
                new() { Price = 10, Sold = true },
                new() { Price = 50, Sold = false },
                new() { Price = 15, Sold = false },
            };

            Assert.That(BotModalPolicy.FirstAffordable(items, 20), Is.EqualTo(2));
            Assert.That(BotModalPolicy.FirstAffordable(items, 0), Is.EqualTo(-1));
        }
    }
}
