using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class SignatureAbilityPulseTests
    {
        private sealed class FakeDamageSource : IDamageSource
        {
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public FakeHasHealth(ISignalBus signalBus, float maximum)
            {
                this.Health = new Health(this, signalBus, maximum);
                this.Health.Reset();
            }

            public IHealth Health { get; }
        }

        [Test]
        public void ApplyHits_DamagesDistinctTargetsOnce()
        {
            var bus = new SignalBus();
            var self = new FakeHasHealth(bus, 100f);
            var a = new FakeHasHealth(bus, 100f);
            var b = new FakeHasHealth(bus, 100f);
            var source = new FakeDamageSource();

            var hitCount = SignatureAbilityPulse.ApplyHits(
                source,
                self,
                new[] { a, b, a },
                40f);

            Assert.That(hitCount, Is.EqualTo(2));
            Assert.That(a.Health.Current.Value, Is.EqualTo(60f).Within(0.0001f));
            Assert.That(b.Health.Current.Value, Is.EqualTo(60f).Within(0.0001f));
            Assert.That(self.Health.Current.Value, Is.EqualTo(100f).Within(0.0001f));
        }

        [Test]
        public void ApplyHits_SkipsSelf()
        {
            var bus = new SignalBus();
            var self = new FakeHasHealth(bus, 100f);
            var source = new FakeDamageSource();

            var hitCount = SignatureAbilityPulse.ApplyHits(
                source,
                self,
                new[] { self },
                40f);

            Assert.That(hitCount, Is.EqualTo(0));
            Assert.That(self.Health.Current.Value, Is.EqualTo(100f).Within(0.0001f));
        }

        [Test]
        public void ApplyHits_WithNullOrZeroDamage_ReturnsZero()
        {
            var bus = new SignalBus();
            var self = new FakeHasHealth(bus, 100f);
            var target = new FakeHasHealth(bus, 100f);
            var source = new FakeDamageSource();

            Assert.That(
                SignatureAbilityPulse.ApplyHits(null, self, new[] { target }, 40f),
                Is.EqualTo(0));
            Assert.That(
                SignatureAbilityPulse.ApplyHits(source, self, (IEnumerable<IHasHealth>)null, 40f),
                Is.EqualTo(0));
            Assert.That(
                SignatureAbilityPulse.ApplyHits(source, self, new[] { target }, 0f),
                Is.EqualTo(0));
            Assert.That(target.Health.Current.Value, Is.EqualTo(100f).Within(0.0001f));
        }
    }
}
