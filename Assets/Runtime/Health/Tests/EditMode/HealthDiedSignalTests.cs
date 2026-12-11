using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Tests.EditMode
{
    public class HealthDiedSignalTests
    {
        private sealed class DummyEntity : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        [Test]
        public void TakeDamage_ToZero_PublishesDiedOnce()
        {
            var bus = new SignalBus();
            var diedCount = 0;
            bus.Subscribe<DiedSignal>(_ => diedCount++);

            var entity = new DummyEntity();
            var health = new Health(entity, bus, 10f);
            entity.Health = health;

            health.TakeDamage(null, 4f, null);
            Assert.That(diedCount, Is.EqualTo(0));
            Assert.That(health.IsDead, Is.False);

            health.TakeDamage(null, 10f, null);
            Assert.That(diedCount, Is.EqualTo(1));
            Assert.That(health.IsDead, Is.True);
            Assert.That(health.Current.Value, Is.EqualTo(0f));

            health.TakeDamage(null, 5f, null);
            Assert.That(diedCount, Is.EqualTo(1));
        }

        [Test]
        public void Reset_ClearsDeadState()
        {
            var bus = new SignalBus();
            var entity = new DummyEntity();
            var health = new Health(entity, bus, 10f);
            entity.Health = health;

            health.TakeDamage(null, 10f, null);
            Assert.That(health.IsDead, Is.True);

            health.Reset();
            Assert.That(health.IsDead, Is.False);
            Assert.That(health.Current.Value, Is.EqualTo(10f));
        }

        [Test]
        public void TakeDamage_WhenInvulnerable_IsNoOp()
        {
            var bus = new SignalBus();
            var damagedCount = 0;
            bus.Subscribe<DamagedSignal>(_ => damagedCount++);

            var entity = new DummyEntity();
            var health = new Health(entity, bus, 10f);
            entity.Health = health;
            health.IsInvulnerable = true;

            health.TakeDamage(null, 5f, null);

            Assert.That(health.Current.Value, Is.EqualTo(10f));
            Assert.That(health.IsDead, Is.False);
            Assert.That(damagedCount, Is.EqualTo(0));
        }
    }
}
