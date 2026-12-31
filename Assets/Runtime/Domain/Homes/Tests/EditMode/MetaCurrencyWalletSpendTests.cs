using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Homes
{
    public class MetaCurrencyWalletSpendTests
    {
        [Test]
        public void TrySpend_SucceedsAndRaisesBalanceChanged()
        {
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            wallet.Add(30);
            var changed = 0;
            wallet.BalanceChanged += () => changed++;

            Assert.That(wallet.TrySpend(10), Is.True);
            Assert.That(wallet.Balance, Is.EqualTo(20));
            Assert.That(changed, Is.EqualTo(1));
        }

        [Test]
        public void TrySpend_FailsWhenInsufficient_DoesNotChangeBalance()
        {
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            wallet.Add(5);
            var changed = 0;
            wallet.BalanceChanged += () => changed++;

            Assert.That(wallet.TrySpend(6), Is.False);
            Assert.That(wallet.Balance, Is.EqualTo(5));
            Assert.That(changed, Is.EqualTo(0));
        }
    }
}
