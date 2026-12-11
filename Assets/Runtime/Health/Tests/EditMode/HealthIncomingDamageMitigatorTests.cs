using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Tests.EditMode
{
    public class HealthIncomingDamageMitigatorTests
    {
        private sealed class DummyEntity : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        private sealed class ScaleMitigator : IIncomingDamageMitigator
        {
            public float Scale { get; set; } = 0.5f;

            public float MitigateIncomingDamage(IDamageSource source, float amount, IDamageType type)
            {
                return amount * this.Scale;
            }
        }

        private sealed class ZeroMitigator : IIncomingDamageMitigator
        {
            public float MitigateIncomingDamage(IDamageSource source, float amount, IDamageType type)
            {
                return 0f;
            }
        }

        private static Health CreateHealth(out SignalBus bus)
        {
            bus = new SignalBus();
            var entity = new DummyEntity();
            var health = new Health(entity, bus, 100f);
            entity.Health = health;
            return health;
        }

        [Test]
        public void Mitigator_ReducesAppliedDamageAndSignalAmount()
        {
            var health = CreateHealth(out var bus);
            float signaled = -1f;
            bus.Subscribe<DamagedSignal>(s => signaled = s.Amount);

            health.AddDamageMitigator(new ScaleMitigator { Scale = 0.5f });
            health.TakeDamage(null, 20f, null);

            Assert.That(health.Current.Value, Is.EqualTo(90f));
            Assert.That(signaled, Is.EqualTo(10f));
        }

        [Test]
        public void Mitigator_ReturningZero_SkipsDamageAndSignal()
        {
            var health = CreateHealth(out var bus);
            var damagedCount = 0;
            bus.Subscribe<DamagedSignal>(_ => damagedCount++);

            health.AddDamageMitigator(new ZeroMitigator());
            health.TakeDamage(null, 20f, null);

            Assert.That(health.Current.Value, Is.EqualTo(100f));
            Assert.That(damagedCount, Is.EqualTo(0));
        }

        [Test]
        public void RemoveMitigator_RestoresFullDamage()
        {
            var health = CreateHealth(out _);
            var mitigator = new ScaleMitigator { Scale = 0.5f };
            health.AddDamageMitigator(mitigator);
            health.RemoveDamageMitigator(mitigator);
            health.TakeDamage(null, 20f, null);
            Assert.That(health.Current.Value, Is.EqualTo(80f));
        }
    }
}
