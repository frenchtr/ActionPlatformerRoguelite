using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Runs.Gold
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

        [Test]
        public void BalanceChanged_FiresOnlyWhenBalanceChanges()
        {
            var wallet = new GoldWallet();
            var raised = 0;
            wallet.BalanceChanged += () => raised++;

            wallet.Add(0);
            wallet.Add(-3);
            wallet.TrySpend(1);
            wallet.Reset();
            Assert.That(raised, Is.EqualTo(0));

            wallet.Add(10);
            Assert.That(raised, Is.EqualTo(1));

            Assert.That(wallet.TrySpend(4), Is.True);
            Assert.That(raised, Is.EqualTo(2));

            Assert.That(wallet.TrySpend(20), Is.False);
            Assert.That(raised, Is.EqualTo(2));

            wallet.Reset();
            Assert.That(raised, Is.EqualTo(3));
            Assert.That(wallet.Balance, Is.EqualTo(0));

            wallet.Reset();
            Assert.That(raised, Is.EqualTo(3));
        }
    }
}
