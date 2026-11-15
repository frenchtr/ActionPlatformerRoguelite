using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Gold
{
    public class GoldWalletTests
    {
        [Test]
        public void Add_IncreasesBalance_IgnoresNonPositive()
        {
            var wallet = new GoldWallet();
            wallet.Add(10);
            wallet.Add(0);
            wallet.Add(-5);

            Assert.That(wallet.Balance, Is.EqualTo(10));
        }

        [Test]
        public void TrySpend_SucceedsWhenAffordable_FailsOtherwise()
        {
            var wallet = new GoldWallet();
            wallet.Add(20);

            Assert.That(wallet.TrySpend(15), Is.True);
            Assert.That(wallet.Balance, Is.EqualTo(5));
            Assert.That(wallet.TrySpend(6), Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(5));
            Assert.That(wallet.TrySpend(0), Is.False);
        }

        [Test]
        public void Reset_ClearsBalance()
        {
            var wallet = new GoldWallet();
            wallet.Add(12);
            wallet.Reset();
            Assert.That(wallet.Balance, Is.EqualTo(0));
        }
    }
}
