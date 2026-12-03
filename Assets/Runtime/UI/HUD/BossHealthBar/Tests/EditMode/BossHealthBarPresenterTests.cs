using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.BossHealthBar;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class BossHealthBarPresenterTests
    {
        private sealed class FakeEntity : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        private sealed class FakeView : IBossHealthBarView
        {
            public float LastAnimated { get; private set; } = -1f;
            public float LastSet { get; private set; } = -1f;
            public string LastName { get; private set; }
            public bool LastVisible { get; private set; }

            public void AnimateTo(float percentage) => this.LastAnimated = percentage;
            public void SetTo(float percentage) => this.LastSet = percentage;
            public void SetName(string bossName) => this.LastName = bossName;
            public void Show(bool visible) => this.LastVisible = visible;
        }

        [Test]
        public void Initialize_SetsNameAndShowsBar()
        {
            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new BossHealthBarPresenter(view, bus, entity, "Boss");
            presenter.Initialize();

            Assert.That(view.LastName, Is.EqualTo("Boss"));
            Assert.That(view.LastVisible, Is.True);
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
            var presenter = new BossHealthBarPresenter(view, bus, entity, "Boss");
            presenter.Initialize();

            health.TakeDamage(null, 38f, null);
            bus.Publish(new DamagedSignal { Target = entity, Amount = 38f });

            Assert.That(view.LastAnimated, Is.EqualTo(0.62f).Within(0.0001f));
            presenter.Dispose();
        }

        [Test]
        public void DamagedSignal_ForOtherEntity_IsIgnored()
        {
            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;

            var other = new FakeEntity();
            using var otherHealth = new Health(other, null, 100f);
            other.Health = otherHealth;

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new BossHealthBarPresenter(view, bus, entity, "Boss");
            presenter.Initialize();

            bus.Publish(new DamagedSignal { Target = other, Amount = 10f });

            Assert.That(view.LastAnimated, Is.EqualTo(-1f));
            presenter.Dispose();
        }

        [Test]
        public void HealthResetSignal_SetsViewToFull()
        {
            var entity = new FakeEntity();
            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new BossHealthBarPresenter(view, bus, entity, "Boss");
            presenter.Initialize();

            bus.Publish(new HealthResetSignal { Target = entity });

            Assert.That(view.LastSet, Is.EqualTo(1f));
            presenter.Dispose();
        }

        [Test]
        public void DiedSignal_HidesBar()
        {
            var entity = new FakeEntity();
            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new BossHealthBarPresenter(view, bus, entity, "Boss");
            presenter.Initialize();

            bus.Publish(new DiedSignal { Target = entity });

            Assert.That(view.LastVisible, Is.False);
            presenter.Dispose();
        }

        [Test]
        public void Dispose_UnsubscribesFromSignals()
        {
            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new BossHealthBarPresenter(view, bus, entity, "Boss");
            presenter.Initialize();
            presenter.Dispose();

            bus.Publish(new DamagedSignal { Target = entity, Amount = 10f });

            Assert.That(view.LastAnimated, Is.EqualTo(-1f));
        }
    }
}
