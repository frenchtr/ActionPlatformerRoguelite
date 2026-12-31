using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Heartbeat;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Vitals.BloodVignette;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class BloodVignettePresenterTests
    {
        private sealed class FakeEntity : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        private sealed class FakeView : IBloodVignetteView
        {
            public float LastAnimated { get; private set; } = -1f;

            public float LastSet { get; private set; } = -1f;

            public int PulseIns { get; private set; }

            public int PulseOuts { get; private set; }

            public void AnimateTo(float percentage) => this.LastAnimated = percentage;

            public void SetTo(float percentage) => this.LastSet = percentage;

            public void PulseIn() => this.PulseIns++;

            public void PulseOut() => this.PulseOuts++;
        }

        [Test]
        public void DamagedSignal_AnimatesViewToHealthPercentage()
        {
            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new BloodVignettePresenter(view, bus, entity);
            presenter.Initialize();

            health.TakeDamage(null, 80f, null);
            bus.Publish(new DamagedSignal { Target = entity, Amount = 80f });

            Assert.That(view.LastAnimated, Is.EqualTo(0.2f).Within(0.0001f));
            presenter.Dispose();
        }

        [Test]
        public void HealedSignal_AnimatesViewToHealthPercentage()
        {
            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;
            health.TakeDamage(null, 80f, null);

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new BloodVignettePresenter(view, bus, entity);
            presenter.Initialize();

            health.Heal(null, 30f);
            bus.Publish(new HealedSignal { Target = entity, Amount = 30f });

            Assert.That(view.LastAnimated, Is.EqualTo(0.5f).Within(0.0001f));
            presenter.Dispose();
        }

        [Test]
        public void HealthSpentSignal_AnimatesViewToHealthPercentage()
        {
            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new BloodVignettePresenter(view, bus, entity);
            presenter.Initialize();

            health.Spend(null, 75f);
            bus.Publish(new HealthSpentSignal { Target = entity, Amount = 75f });

            Assert.That(view.LastAnimated, Is.EqualTo(0.25f).Within(0.0001f));
            presenter.Dispose();
        }

        [Test]
        public void HealthResetSignal_SnapsViewToFullHealth()
        {
            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;
            health.Spend(null, 80f);

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new BloodVignettePresenter(view, bus, entity);
            presenter.Initialize();

            health.Reset();
            bus.Publish(new HealthResetSignal { Target = entity });

            Assert.That(view.LastSet, Is.EqualTo(1f));
            Assert.That(view.LastAnimated, Is.EqualTo(-1f));
            presenter.Dispose();
        }

        [Test]
        public void DamagedSignal_ForOtherEntity_DoesNotAnimate()
        {
            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;

            var other = new FakeEntity();
            using var otherHealth = new Health(other, null, 100f);
            other.Health = otherHealth;
            otherHealth.TakeDamage(null, 80f, null);

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new BloodVignettePresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new DamagedSignal { Target = other, Amount = 80f });

            Assert.That(view.LastAnimated, Is.EqualTo(-1f));
            presenter.Dispose();
        }

        [Test]
        public void HeartbeatIn_PulsesTheVignetteIn()
        {
            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;
            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new BloodVignettePresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new HeartbeatBeatSignal { Beat = HeartbeatBeat.In, Volume = 0.5f });

            Assert.That(view.PulseIns, Is.EqualTo(1));
            Assert.That(view.PulseOuts, Is.EqualTo(0));
            presenter.Dispose();
        }

        [Test]
        public void HeartbeatOut_PulsesTheVignetteOut()
        {
            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;
            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new BloodVignettePresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new HeartbeatBeatSignal { Beat = HeartbeatBeat.Out, Volume = 0.5f });

            Assert.That(view.PulseOuts, Is.EqualTo(1));
            Assert.That(view.PulseIns, Is.EqualTo(0));
            presenter.Dispose();
        }

        [Test]
        public void DiedSignal_ReleasesThePulse()
        {
            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;
            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new BloodVignettePresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new DiedSignal { Target = entity });

            Assert.That(view.PulseOuts, Is.EqualTo(1));
            presenter.Dispose();
        }

        [Test]
        public void DiedSignal_ForOtherEntity_DoesNotReleaseThePulse()
        {
            var entity = new FakeEntity();
            using var health = new Health(entity, null, 100f);
            entity.Health = health;
            var other = new FakeEntity();
            using var otherHealth = new Health(other, null, 100f);
            other.Health = otherHealth;
            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = new BloodVignettePresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new DiedSignal { Target = other });

            Assert.That(view.PulseOuts, Is.EqualTo(0));
            presenter.Dispose();
        }
    }
}
