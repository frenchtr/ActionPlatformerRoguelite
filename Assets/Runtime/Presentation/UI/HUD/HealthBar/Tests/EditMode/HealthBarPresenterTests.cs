using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.HealthBar;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class HealthBarPresenterTests
    {
        private sealed class FakeEntity : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        private sealed class FakeView : IHealthBarView
        {
            public float LastAnimated { get; private set; } = -1f;
            public float LastSet { get; private set; } = -1f;
            public float LastFlashed { get; private set; } = -1f;

            public void AnimateTo(float percentage) => this.LastAnimated = percentage;
            public void SetTo(float percentage) => this.LastSet = percentage;
            public void FlashDenied(float percentage) => this.LastFlashed = percentage;
        }

        [Test]
        public void HealthSpentSignal_AnimatesViewToHealthPercentage()
        {
            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new HealthBarPresenter(view, bus, entity);
            presenter.Initialize();

            health.Spend(null, 25f);
            bus.Publish(new HealthSpentSignal { Target = entity, Amount = 25f });

            Assert.That(view.LastAnimated, Is.EqualTo(0.75f).Within(0.0001f));
            presenter.Dispose();
        }

        [Test]
        public void DamagedSignal_AnimatesViewToHealthPercentage()
        {
            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new HealthBarPresenter(view, bus, entity);
            presenter.Initialize();

            health.TakeDamage(null, 40f, null);
            bus.Publish(new DamagedSignal { Target = entity, Amount = 40f });

            Assert.That(view.LastAnimated, Is.EqualTo(0.6f).Within(0.0001f));
            presenter.Dispose();
        }

        [Test]
        public void HealthDeniedSignal_FlashesCurrentPercentage()
        {
            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;
            health.Spend(null, 25f);

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new HealthBarPresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new HealthDeniedSignal { Target = entity });

            Assert.That(view.LastFlashed, Is.EqualTo(0.75f).Within(0.0001f));
            presenter.Dispose();
        }

        [Test]
        public void HealthDeniedSignal_ForOtherEntity_DoesNotFlash()
        {
            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;

            var other = new FakeEntity();
            using var otherHealth = new Health(other, null, 100f);
            other.Health = otherHealth;
            otherHealth.Spend(null, 40f);

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new HealthBarPresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new HealthDeniedSignal { Target = other });

            Assert.That(view.LastFlashed, Is.EqualTo(-1f));
            presenter.Dispose();
        }

        [Test]
        public void HealthDeniedSignal_WhenEmpty_PassesZero()
        {
            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;
            health.Spend(null, 100f);

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new HealthBarPresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new HealthDeniedSignal { Target = entity });

            Assert.That(view.LastFlashed, Is.EqualTo(0f));
            presenter.Dispose();
        }
    }
}
