using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shops;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Shops
{
    public sealed class ShopsVisitTests
    {
        [Test]
        public void OpenPurchaseLeaveAndClearStock_UseTheVisitCommands()
        {
            var openId = (string)null;
            var purchased = -1;
            var left = false;
            var cleared = false;
            var shops = new ShopsVisit(
                shopId =>
                {
                    openId = shopId;
                    return true;
                },
                index =>
                {
                    purchased = index;
                    return true;
                },
                () => left = true,
                () => cleared = true,
                () => openId != null && !left,
                () => openId);

            Assert.That(shops.OpenShop("Shop_2"), Is.True);
            Assert.That(shops.IsOpen, Is.True);
            Assert.That(shops.OpenShopId, Is.EqualTo("Shop_2"));
            Assert.That(shops.TryPurchase(1), Is.True);
            Assert.That(purchased, Is.EqualTo(1));

            shops.Leave();
            Assert.That(left, Is.True);
            Assert.That(shops.IsOpen, Is.False);

            shops.ClearStock();
            Assert.That(cleared, Is.True);
        }
    }
}
