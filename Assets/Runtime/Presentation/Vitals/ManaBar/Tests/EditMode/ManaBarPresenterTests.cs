using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Vitals.ManaBar;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class ManaBarPresenterTests
    {
        private sealed class FakeEntity : IHasMana
        {
            public IMana Mana { get; set; }
        }

        private sealed class FakeView : IManaBarView
        {
            public float LastAnimated { get; private set; } = -1f;
            public float LastSet { get; private set; } = -1f;
            public float LastFlashed { get; private set; } = -1f;

            public void AnimateTo(float percentage) => this.LastAnimated = percentage;
            public void SetTo(float percentage) => this.LastSet = percentage;
            public void FlashDenied(float percentage) => this.LastFlashed = percentage;
        }

        [Test]
        public void SpentSignal_AnimatesViewToManaPercentage()
        {
            var entity = new FakeEntity();
            using var mana = new Mana(entity, null, 100f);
            entity.Mana = mana;

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new ManaBarPresenter(view, bus, entity);
            presenter.Initialize();

            mana.Spend(null, 25f);
            bus.Publish(new SpentSignal { Target = entity, Amount = 25f });

            Assert.That(view.LastAnimated, Is.EqualTo(0.75f).Within(0.0001f));
            presenter.Dispose();
        }

        [Test]
        public void RestoredSignal_AnimatesViewToManaPercentage()
        {
            var entity = new FakeEntity();
            using var mana = new Mana(entity, null, 100f);
            entity.Mana = mana;
            mana.Spend(null, 40f);

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new ManaBarPresenter(view, bus, entity);
            presenter.Initialize();

            mana.Restore(null, 10f);
            bus.Publish(new RestoredSignal { Target = entity, Amount = 10f });

            Assert.That(view.LastAnimated, Is.EqualTo(0.7f).Within(0.0001f));
            presenter.Dispose();
        }

        [Test]
        public void ManaResetSignal_SetsViewToFull()
        {
            var entity = new FakeEntity();
            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new ManaBarPresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new ManaResetSignal { Target = entity });

            Assert.That(view.LastSet, Is.EqualTo(1f));
            presenter.Dispose();
        }

        [Test]
        public void ManaDeniedSignal_FlashesCurrentPercentage()
        {
            var entity = new FakeEntity();
            using var mana = new Mana(entity, null, 100f);
            entity.Mana = mana;
            mana.Spend(null, 25f);

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new ManaBarPresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new ManaDeniedSignal { Target = entity });

            Assert.That(view.LastFlashed, Is.EqualTo(0.75f).Within(0.0001f));
            presenter.Dispose();
        }

        [Test]
        public void ManaDeniedSignal_ForOtherEntity_DoesNotFlash()
        {
            var entity = new FakeEntity();
            using var mana = new Mana(entity, null, 100f);
            entity.Mana = mana;

            var other = new FakeEntity();
            using var otherMana = new Mana(other, null, 100f);
            other.Mana = otherMana;
            otherMana.Spend(null, 50f);

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new ManaBarPresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new ManaDeniedSignal { Target = other });

            Assert.That(view.LastFlashed, Is.EqualTo(-1f));
            presenter.Dispose();
        }

        [Test]
        public void ManaDeniedSignal_WhenEmpty_PassesZero()
        {
            var entity = new FakeEntity();
            using var mana = new Mana(entity, null, 100f);
            entity.Mana = mana;
            mana.Spend(null, 100f);

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new ManaBarPresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new ManaDeniedSignal { Target = entity });

            Assert.That(view.LastFlashed, Is.EqualTo(0f));
            presenter.Dispose();
        }
    }
}
