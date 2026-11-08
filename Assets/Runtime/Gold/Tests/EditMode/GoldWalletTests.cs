using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Gold
{
    public class GoldWalletTests
    {
        [Test]
        public void Add_IncreasesBalance()
        {
            var wallet = ScriptableObject.CreateInstance<GoldWallet>();

            wallet.Add(25);

            Assert.AreEqual(25, wallet.Balance);
            Object.DestroyImmediate(wallet);
        }

        [Test]
        public void TrySpend_WhenAffordable_DecreasesBalance()
        {
            var wallet = ScriptableObject.CreateInstance<GoldWallet>();
            wallet.Add(40);

            Assert.IsTrue(wallet.TrySpend(15));
            Assert.AreEqual(25, wallet.Balance);
            Object.DestroyImmediate(wallet);
        }

        [Test]
        public void TrySpend_WhenUnaffordable_LeavesBalanceUnchanged()
        {
            var wallet = ScriptableObject.CreateInstance<GoldWallet>();
            wallet.Add(10);

            Assert.IsFalse(wallet.TrySpend(15));
            Assert.AreEqual(10, wallet.Balance);
            Object.DestroyImmediate(wallet);
        }

        [Test]
        public void ResetBalance_ZerosWallet()
        {
            var wallet = ScriptableObject.CreateInstance<GoldWallet>();
            wallet.Add(50);
            wallet.ResetBalance();

            Assert.AreEqual(0, wallet.Balance);
            Object.DestroyImmediate(wallet);
        }
    }
}
