using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Runs.Gold
{
    public class EnemyGoldDropTests
    {
        [Test]
        public void Died_GrantsOwnGoldOnce()
        {
            var bus = new SignalBus();
            var wallet = new GoldWallet();
            var victim = new FakeHealth();
            var other = new FakeHealth();
            using var grant = new EnemyGoldDropGrant(
                bus,
                wallet,
                target => ReferenceEquals(target, victim)
                    ? new EnemyGoldReading { Found = true, Amount = 2 }
                    : default);

            bus.Publish(new DiedSignal { Target = victim });
            bus.Publish(new DiedSignal { Target = victim });
            bus.Publish(new DiedSignal { Target = other });

            Assert.That(wallet.Balance, Is.EqualTo(2));
        }

        [Test]
        public void Died_WhenGoldIsZero_DoesNotGrant()
        {
            var bus = new SignalBus();
            var wallet = new GoldWallet();
            using var grant = new EnemyGoldDropGrant(
                bus,
                wallet,
                _ => new EnemyGoldReading { Found = true, Amount = 0 });

            bus.Publish(new DiedSignal { Target = new FakeHealth() });

            Assert.That(wallet.Balance, Is.EqualTo(0));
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

        private sealed class FakeHealth : IHasHealth
        {
            public IHealth Health => null;
        }
    }
}
