using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.Signals;
using ManaState = TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana.Mana;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Tests.EditMode
{
    public class DamageMitigatorTests
    {
        private sealed class DummyHealth : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        private sealed class DummyMana : IHasMana
        {
            public IMana Mana { get; set; }
        }

        [Test]
        public void Percentage_AbsorbsShareAndSpendsTheSameMana()
        {
            var health = CreateHealth();
            var mana = CreateMana(100f);
            var mitigator = new DamageMitigator(mana, 0.1f, 0f);
            health.AddDamageMitigator(mitigator);

            health.TakeDamage(null, 50f, null);

            Assert.That(mana.Current.Value, Is.EqualTo(95f).Within(0.01f));
            Assert.That(health.Current.Value, Is.EqualTo(55f).Within(0.01f));
        }

        [Test]
        public void EmptyMana_LetsTheHitThrough()
        {
            var health = CreateHealth();
            var mana = CreateMana(0f);
            health.AddDamageMitigator(new DamageMitigator(mana, 0.5f, 0f));

            health.TakeDamage(null, 25f, null);

            Assert.That(mana.Current.Value, Is.EqualTo(0f).Within(0.01f));
            Assert.That(health.Current.Value, Is.EqualTo(75f).Within(0.01f));
        }

        [Test]
        public void FlatAmount_AbsorbsFlatPlusPercentage()
        {
            var health = CreateHealth();
            var mana = CreateMana(100f);
            health.AddDamageMitigator(new DamageMitigator(mana, 0.1f, 5f));

            health.TakeDamage(null, 50f, null);

            Assert.That(mana.Current.Value, Is.EqualTo(90f).Within(0.01f));
            Assert.That(health.Current.Value, Is.EqualTo(60f).Within(0.01f));
        }

        [Test]
        public void PartialMana_SpendsRemainingManaAndReturnsTheRest()
        {
            var health = CreateHealth();
            var mana = CreateMana(3f);
            health.AddDamageMitigator(new DamageMitigator(mana, 0.1f, 0f));

            health.TakeDamage(null, 50f, null);

            Assert.That(mana.Current.Value, Is.EqualTo(0f).Within(0.01f));
            Assert.That(health.Current.Value, Is.EqualTo(53f).Within(0.01f));
        }

        [Test]
        public void Removal_StopsFurtherMitigation()
        {
            var health = CreateHealth();
            var mana = CreateMana(100f);
            health.AddDamageMitigator(new DamageMitigator(mana, 0.5f, 0f));
            health.RemoveDamageMitigators<DamageMitigator>();

            health.TakeDamage(null, 20f, null);

            Assert.That(mana.Current.Value, Is.EqualTo(100f).Within(0.01f));
            Assert.That(health.Current.Value, Is.EqualTo(80f).Within(0.01f));
        }

        private static Health CreateHealth()
        {
            var entity = new DummyHealth();
            var health = new Health(entity, new SignalBus(), 100f);
            entity.Health = health;
            return health;
        }

        private static ManaState CreateMana(float current)
        {
            var mana = new ManaState(new DummyMana(), new SignalBus(), 100f);
            mana.Current.Base = current;
            return mana;
        }
    }
}
