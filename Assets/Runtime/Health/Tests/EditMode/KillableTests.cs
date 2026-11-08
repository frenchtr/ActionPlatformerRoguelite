using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class KillableTests
    {
        [Test]
        public void Kill_PublishesKilledSignal_Once()
        {
            var bus = new SignalBus();
            var entity = new FakeHasHealth(bus, 100f);
            var kills = new List<KilledSignal>();
            bus.Subscribe<KilledSignal>(signal => kills.Add(signal));

            using var killable = new Killable(entity, bus, destroyOnKill: false);

            killable.Kill();
            killable.Kill();

            Assert.That(killable.IsKilled, Is.True);
            Assert.That(kills.Count, Is.EqualTo(1));
            Assert.That(kills[0].Target, Is.SameAs(entity));
        }

        [Test]
        public void DamagedToZero_KillsEntity_WithKiller()
        {
            var bus = new SignalBus();
            var entity = new FakeHasHealth(bus, 10f);
            var killer = new FakeDamageSource();
            var kills = new List<KilledSignal>();
            bus.Subscribe<KilledSignal>(signal => kills.Add(signal));

            using var killable = new Killable(entity, bus, destroyOnKill: false);

            entity.Health.TakeDamage(killer, 10f, null);

            Assert.That(killable.IsKilled, Is.True);
            Assert.That(kills.Count, Is.EqualTo(1));
            Assert.That(kills[0].Killer, Is.SameAs(killer));
        }

        [Test]
        public void DamagedAboveZero_DoesNotKill()
        {
            var bus = new SignalBus();
            var entity = new FakeHasHealth(bus, 10f);
            var kills = 0;
            bus.Subscribe<KilledSignal>(_ => kills++);

            using var killable = new Killable(entity, bus, destroyOnKill: false);

            entity.Health.TakeDamage(null, 3f, null);

            Assert.That(killable.IsKilled, Is.False);
            Assert.That(kills, Is.EqualTo(0));
        }

        [Test]
        public void Kill_WithDestroyOnKill_InvokesDestroy()
        {
            var bus = new SignalBus();
            var entity = new FakeHasHealth(bus, 1f);
            var destroyed = false;

            using var killable = new Killable(entity, bus, destroyOnKill: true, () => destroyed = true);

            killable.Kill();

            Assert.That(destroyed, Is.True);
        }

        [Test]
        public void Kill_WithoutDestroyOnKill_DoesNotInvokeDestroy()
        {
            var bus = new SignalBus();
            var entity = new FakeHasHealth(bus, 1f);
            var destroyed = false;

            using var killable = new Killable(entity, bus, destroyOnKill: false, () => destroyed = true);

            killable.Kill();

            Assert.That(destroyed, Is.False);
        }

        [Test]
        public void DamagedForOtherEntity_IsIgnored()
        {
            var bus = new SignalBus();
            var entity = new FakeHasHealth(bus, 10f);
            var other = new FakeHasHealth(bus, 10f);
            var kills = 0;
            bus.Subscribe<KilledSignal>(_ => kills++);

            using var killable = new Killable(entity, bus, destroyOnKill: false);

            other.Health.TakeDamage(null, 10f, null);

            Assert.That(killable.IsKilled, Is.False);
            Assert.That(kills, Is.EqualTo(0));
        }

        [Test]
        public void Revive_ClearsKilledState()
        {
            var bus = new SignalBus();
            var entity = new FakeHasHealth(bus, 10f);

            using var killable = new Killable(entity, bus, destroyOnKill: false);
            killable.Kill();

            killable.Revive();

            Assert.That(killable.IsKilled, Is.False);
        }

        [Test]
        public void HealthReset_AutoRevives()
        {
            var bus = new SignalBus();
            var entity = new FakeHasHealth(bus, 10f);
            var kills = 0;
            bus.Subscribe<KilledSignal>(_ => kills++);

            using var killable = new Killable(entity, bus, destroyOnKill: false);
            entity.Health.TakeDamage(new FakeDamageSource(), 10f, null);
            Assert.That(killable.IsKilled, Is.True);

            entity.Health.Reset();

            Assert.That(killable.IsKilled, Is.False);

            entity.Health.TakeDamage(new FakeDamageSource(), 10f, null);
            Assert.That(kills, Is.EqualTo(2));
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public FakeHasHealth(ISignalBus signalBus, float maximum)
            {
                this.Health = new global::TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health(this, signalBus, maximum);
                this.Health.Reset();
            }

            public IHealth Health { get; }
        }

        private sealed class FakeDamageSource : IDamageSource
        {
        }
    }
}
