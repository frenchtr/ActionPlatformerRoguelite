using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class ManaTests
    {
        private sealed class TestEntity : IHasMana
        {
            public IMana Mana { get; set; }
        }

        private sealed class TestSpendSource : IManaSpendSource
        {
        }

        private sealed class TestRestoreSource : IManaRestoreSource
        {
        }

        [Test]
        public void Constructor_InitializesCurrentAndMaximumToBaseValue()
        {
            var entity = new TestEntity();
            using var mana = new Mana(entity, null, 75f);
            IMana asInterface = mana;

            Assert.That(mana.Current.Value, Is.EqualTo(75f));
            Assert.That(mana.Maximum.Value, Is.EqualTo(75f));
            Assert.That(asInterface.GetPercentage(), Is.EqualTo(1f));
        }

        [Test]
        public void Spend_ReducesCurrentAndClampsAtZero()
        {
            var entity = new TestEntity();
            using var mana = new Mana(entity, null, 50f);

            mana.Spend(new TestSpendSource(), 20f);
            Assert.That(mana.Current.Value, Is.EqualTo(30f));

            mana.Spend(new TestSpendSource(), 100f);
            Assert.That(mana.Current.Value, Is.EqualTo(0f));
        }

        [Test]
        public void Restore_IncreasesCurrentAndClampsAtMaximum()
        {
            var entity = new TestEntity();
            using var mana = new Mana(entity, null, 50f);

            mana.Spend(null, 30f);
            mana.Restore(new TestRestoreSource(), 10f);
            Assert.That(mana.Current.Value, Is.EqualTo(30f));

            mana.Restore(new TestRestoreSource(), 100f);
            Assert.That(mana.Current.Value, Is.EqualTo(50f));
        }

        [Test]
        public void Reset_RestoresCurrentToMaximum()
        {
            var entity = new TestEntity();
            using var mana = new Mana(entity, null, 40f);

            mana.Spend(null, 25f);
            mana.Reset();

            Assert.That(mana.Current.Value, Is.EqualTo(40f));
        }

        [Test]
        public void MaximumDecrease_ClampsCurrent()
        {
            var entity = new TestEntity();
            using var mana = new Mana(entity, null, 100f);

            mana.Maximum.Base = 40f;

            Assert.That(mana.Current.Value, Is.EqualTo(40f));
        }

        [Test]
        public void Spend_WhenFrozen_LeavesCurrentUnchanged()
        {
            var entity = new TestEntity();
            using var mana = new Mana(entity, null, 50f);
            mana.IsFrozen = true;

            mana.Spend(new TestSpendSource(), 20f);

            Assert.That(mana.Current.Value, Is.EqualTo(50f));
        }

        [Test]
        public void Spend_WhenFrozen_DoesNotPublishSpentSignal()
        {
            var entity = new TestEntity();
            var bus = new SignalBus();
            var spentCount = 0;
            bus.Subscribe<SpentSignal>(_ => spentCount++);

            using var mana = new Mana(entity, bus, 50f);
            mana.IsFrozen = true;
            mana.Spend(new TestSpendSource(), 20f);

            Assert.That(mana.Current.Value, Is.EqualTo(50f));
            Assert.That(spentCount, Is.EqualTo(0));
        }

        [Test]
        public void Spend_AfterUnfreeze_ReducesCurrentAgain()
        {
            var entity = new TestEntity();
            using var mana = new Mana(entity, null, 50f);
            mana.IsFrozen = true;
            mana.Spend(new TestSpendSource(), 20f);
            Assert.That(mana.Current.Value, Is.EqualTo(50f));

            mana.IsFrozen = false;
            mana.Spend(new TestSpendSource(), 20f);

            Assert.That(mana.Current.Value, Is.EqualTo(30f));
        }

        [Test]
        public void Spend_PublishesSpentSignal()
        {
            var entity = new TestEntity();
            var bus = new SignalBus();
            SpentSignal? received = null;
            bus.Subscribe<SpentSignal>(signal => received = signal);

            using var mana = new Mana(entity, bus, 100f);
            var source = new TestSpendSource();
            mana.Spend(source, 15f);

            Assert.That(received, Is.Not.Null);
            Assert.That(received.Value.Source, Is.SameAs(source));
            Assert.That(received.Value.Target, Is.SameAs(entity));
            Assert.That(received.Value.Amount, Is.EqualTo(15f));
        }

        [Test]
        public void Restore_PublishesRestoredSignal()
        {
            var entity = new TestEntity();
            var bus = new SignalBus();
            RestoredSignal received = null;
            bus.Subscribe<RestoredSignal>(signal => received = signal);

            using var mana = new Mana(entity, bus, 100f);
            mana.Spend(null, 40f);
            var source = new TestRestoreSource();
            mana.Restore(source, 12f);

            Assert.That(received, Is.Not.Null);
            Assert.That(received.Source, Is.SameAs(source));
            Assert.That(received.Target, Is.SameAs(entity));
            Assert.That(received.Amount, Is.EqualTo(12f));
        }

        [Test]
        public void Reset_PublishesManaResetSignal()
        {
            var entity = new TestEntity();
            var bus = new SignalBus();
            ManaResetSignal received = null;
            bus.Subscribe<ManaResetSignal>(signal => received = signal);

            using var mana = new Mana(entity, bus, 100f);
            mana.Spend(null, 10f);
            mana.Reset();

            Assert.That(received, Is.Not.Null);
            Assert.That(received.Target, Is.SameAs(entity));
        }

        [Test]
        public void NotifySpendRejected_PublishesDenialWithoutChangingCurrent()
        {
            var entity = new TestEntity();
            var bus = new SignalBus();
            ManaDeniedSignal? received = null;
            bus.Subscribe<ManaDeniedSignal>(signal => received = signal);

            using var mana = new Mana(entity, bus, 100f);
            mana.Spend(null, 40f);
            var source = new TestSpendSource();
            mana.NotifySpendRejected(source);

            Assert.That(mana.Current.Value, Is.EqualTo(60f));
            Assert.That(received, Is.Not.Null);
            Assert.That(received.Value.Source, Is.SameAs(source));
            Assert.That(received.Value.Target, Is.SameAs(entity));
        }
    }
}
