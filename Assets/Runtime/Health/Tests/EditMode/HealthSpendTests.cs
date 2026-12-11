using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Tests.EditMode
{
    public class HealthSpendTests
    {
        private sealed class DummyEntity : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        [Test]
        public void Spend_WhenInvulnerable_StillDeductsHealth()
        {
            var bus = new SignalBus();
            HealthSpentSignal? spent = null;
            var damagedCount = 0;
            bus.Subscribe<HealthSpentSignal>(signal => spent = signal);
            bus.Subscribe<DamagedSignal>(_ => damagedCount++);

            var entity = new DummyEntity();
            var health = new Health(entity, bus, 100f);
            entity.Health = health;
            health.IsInvulnerable = true;

            health.Spend(null, 25f);

            Assert.That(health.Current.Value, Is.EqualTo(75f));
            Assert.That(spent, Is.Not.Null);
            Assert.That(spent.Value.Amount, Is.EqualTo(25f));
            Assert.That(damagedCount, Is.EqualTo(0));
        }

        [Test]
        public void Spend_ToZero_PublishesDiedOnce()
        {
            var bus = new SignalBus();
            var diedCount = 0;
            bus.Subscribe<DiedSignal>(_ => diedCount++);

            var entity = new DummyEntity();
            var health = new Health(entity, bus, 20f);
            entity.Health = health;

            health.Spend(null, 20f);

            Assert.That(health.IsDead, Is.True);
            Assert.That(health.Current.Value, Is.EqualTo(0f));
            Assert.That(diedCount, Is.EqualTo(1));

            health.Spend(null, 5f);
            Assert.That(diedCount, Is.EqualTo(1));
        }

        [Test]
        public void NotifySpendRejected_PublishesDenialWithoutChangingCurrent()
        {
            var bus = new SignalBus();
            HealthDeniedSignal? received = null;
            bus.Subscribe<HealthDeniedSignal>(signal => received = signal);

            var entity = new DummyEntity();
            var health = new Health(entity, bus, 100f);
            entity.Health = health;
            health.Spend(null, 40f);
            health.NotifySpendRejected(null);

            Assert.That(health.Current.Value, Is.EqualTo(60f));
            Assert.That(health.IsDead, Is.False);
            Assert.That(received, Is.Not.Null);
            Assert.That(received.Value.Target, Is.SameAs(entity));
        }
    }
}
