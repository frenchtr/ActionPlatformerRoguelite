using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities.AbilityCooldown;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class AbilityCooldownPresenterTests
    {
        private sealed class FakeCooldown : IAbilityCooldown
        {
            public bool IsReady { get; set; } = true;
            public float Remaining { get; set; }
            public float Duration { get; set; } = 1f;
            public float ReadyPercentage { get; set; } = 1f;

            public float GetReadyPercentage() => this.ReadyPercentage;
        }

        private sealed class FakeEntity : IHasAbilityCooldown
        {
            public IAbilityCooldown AbilityCooldown { get; set; }
        }

        private sealed class FakeIndicatorView : IAbilityCooldownIndicatorView
        {
            public float LastAnimated { get; private set; } = -1f;
            public float LastSet { get; private set; } = -1f;

            public void AnimateTo(float readyPercentage) => this.LastAnimated = readyPercentage;
            public void SetTo(float readyPercentage) => this.LastSet = readyPercentage;
        }

        [Test]
        public void AbilityCastSignal_ForTarget_SetsViewToReadyPercentage()
        {
            var cooldown = new FakeCooldown { ReadyPercentage = 0f, IsReady = false, Remaining = 2f, Duration = 2f };
            var entity = new FakeEntity { AbilityCooldown = cooldown };
            var bus = new SignalBus();
            var view = new FakeIndicatorView();
            var presenter = new AbilityCooldownPresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new AbilityCastSignal { Target = entity });

            Assert.That(view.LastSet, Is.EqualTo(0f).Within(0.0001f));
            presenter.Dispose();
        }

        [Test]
        public void AbilityCastSignal_ForOtherEntity_IsIgnored()
        {
            var entity = new FakeEntity { AbilityCooldown = new FakeCooldown { ReadyPercentage = 1f } };
            var other = new FakeEntity { AbilityCooldown = new FakeCooldown { ReadyPercentage = 0f } };
            var bus = new SignalBus();
            var view = new FakeIndicatorView();
            var presenter = new AbilityCooldownPresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new AbilityCastSignal { Target = other });

            Assert.That(view.LastSet, Is.EqualTo(-1f));
            Assert.That(view.LastAnimated, Is.EqualTo(-1f));
            presenter.Dispose();
        }

        [Test]
        public void AbilityCooldownChangedSignal_WhileCoolingDown_SetsView()
        {
            var cooldown = new FakeCooldown
            {
                ReadyPercentage = 0.4f,
                IsReady = false,
                Remaining = 1.2f,
                Duration = 2f,
            };
            var entity = new FakeEntity { AbilityCooldown = cooldown };
            var bus = new SignalBus();
            var view = new FakeIndicatorView();
            var presenter = new AbilityCooldownPresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new AbilityCooldownChangedSignal
            {
                Target = entity,
                Remaining = cooldown.Remaining,
                Duration = cooldown.Duration,
                IsReady = false,
            });

            Assert.That(view.LastSet, Is.EqualTo(0.4f).Within(0.0001f));
            presenter.Dispose();
        }

        [Test]
        public void AbilityCooldownChangedSignal_WhenReady_SetsView()
        {
            var cooldown = new FakeCooldown
            {
                ReadyPercentage = 1f,
                IsReady = true,
                Remaining = 0f,
                Duration = 2f,
            };
            var entity = new FakeEntity { AbilityCooldown = cooldown };
            var bus = new SignalBus();
            var view = new FakeIndicatorView();
            var presenter = new AbilityCooldownPresenter(view, bus, entity);
            presenter.Initialize();

            bus.Publish(new AbilityCooldownChangedSignal
            {
                Target = entity,
                Remaining = 0f,
                Duration = 2f,
                IsReady = true,
            });

            Assert.That(view.LastSet, Is.EqualTo(1f).Within(0.0001f));
            presenter.Dispose();
        }
    }
}
