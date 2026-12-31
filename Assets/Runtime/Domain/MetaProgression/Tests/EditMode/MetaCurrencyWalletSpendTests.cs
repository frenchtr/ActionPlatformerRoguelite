using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.MetaProgression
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
