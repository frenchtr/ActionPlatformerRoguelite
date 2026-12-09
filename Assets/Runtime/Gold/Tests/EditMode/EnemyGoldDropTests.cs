using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Gold
{
    public class EnemyGoldDropTests
    {
        [Test]
        public void Died_GrantsOwnGoldOnce_AndPublishesThePayout()
        {
            var bus = new SignalBus();
            var wallet = new GoldWallet();
            var victim = new FakeHealth();
            var other = new FakeHealth();
            var position = new Vector3(1f, 2.1f, 0f);
            var drops = new List<GoldDroppedSignal>();
            bus.Subscribe<GoldDroppedSignal>(drops.Add);

            using var grant = new EnemyGoldDropGrant(
                bus,
                wallet,
                target => ReferenceEquals(target, victim)
                    ? new EnemyGoldReading { Found = true, Amount = 2, WorldPosition = position }
                    : default);

            bus.Publish(new DiedSignal { Target = victim });
            bus.Publish(new DiedSignal { Target = victim });
            bus.Publish(new DiedSignal { Target = other });

            Assert.That(wallet.Balance, Is.EqualTo(2));
            Assert.That(drops, Has.Count.EqualTo(1));
            Assert.That(drops[0].Amount, Is.EqualTo(2));
            Assert.That(drops[0].WorldPosition, Is.EqualTo(position));
        }

        [Test]
        public void Died_WhenGoldIsZero_DoesNotGrant()
        {
            var bus = new SignalBus();
            var wallet = new GoldWallet();
            var drops = new List<GoldDroppedSignal>();
            bus.Subscribe<GoldDroppedSignal>(drops.Add);
            using var grant = new EnemyGoldDropGrant(
                bus,
                wallet,
                _ => new EnemyGoldReading { Found = true, Amount = 0, WorldPosition = Vector3.up });

            bus.Publish(new DiedSignal { Target = new FakeHealth() });

            Assert.That(wallet.Balance, Is.EqualTo(0));
            Assert.That(drops, Is.Empty);
        }

        [Test]
        public void Died_AppliesGoldMultiplier()
        {
            var bus = new SignalBus();
            var wallet = new GoldWallet();
            using var grant = new EnemyGoldDropGrant(
                bus,
                wallet,
                _ => new EnemyGoldReading { Found = true, Amount = 2 },
                () => 1.5f);

            bus.Publish(new DiedSignal { Target = new FakeHealth() });

            Assert.That(wallet.Balance, Is.EqualTo(3));
        }

        [Test]
        public void Died_WhenMultiplierRoundsAway_StillPaysOne()
        {
            var bus = new SignalBus();
            var wallet = new GoldWallet();
            using var grant = new EnemyGoldDropGrant(
                bus,
                wallet,
                _ => new EnemyGoldReading { Found = true, Amount = 2 },
                () => 0.1f);

            bus.Publish(new DiedSignal { Target = new FakeHealth() });

            Assert.That(wallet.Balance, Is.EqualTo(1));
        }

        [Test]
        public void Dispose_StopsFurtherGrants()
        {
            var bus = new SignalBus();
            var wallet = new GoldWallet();
            var grant = new EnemyGoldDropGrant(
                bus,
                wallet,
                _ => new EnemyGoldReading { Found = true, Amount = 8 });
            grant.Dispose();

            bus.Publish(new DiedSignal { Target = new FakeHealth() });

            Assert.That(wallet.Balance, Is.EqualTo(0));
        }

        [Test]
        public void Anchor_SitsAboveTheCapsuleCrown()
        {
            var body = new GameObject("body");
            try
            {
                var capsule = body.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(0f, 0.7f, 0f);
                capsule.height = 1.4f;

                var point = EnemyGoldDropAnchor.WorldPosition(capsule);

                Assert.That(point.y, Is.EqualTo(2.1f).Within(0.001f));
                Assert.That(point.y, Is.GreaterThan(1.4f + FloatingTextHeadClearance));
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        private const float FloatingTextHeadClearance = 0.25f;

        private sealed class FakeHealth : IHasHealth
        {
            public IHealth Health => null;
        }
    }
}
