using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Runs.Gold
{
    public class GoldWalletBehaviourTests
    {
        [Test]
        public void AddSpendAndReset_RaiseBalanceChanged()
        {
            var host = new GameObject("GoldWallet");
            var behaviour = host.AddComponent<GoldWalletBehaviour>();
            var raised = 0;
            behaviour.BalanceChanged += () => raised++;

            behaviour.Add(15);
            Assert.That(behaviour.Balance, Is.EqualTo(15));
            Assert.That(raised, Is.EqualTo(1));

            Assert.That(behaviour.TrySpend(5), Is.True);
            Assert.That(behaviour.Balance, Is.EqualTo(10));
            Assert.That(raised, Is.EqualTo(2));

            behaviour.Reset();
            Assert.That(behaviour.Balance, Is.EqualTo(0));
            Assert.That(raised, Is.EqualTo(3));

            Object.DestroyImmediate(host);
        }
    }
}
