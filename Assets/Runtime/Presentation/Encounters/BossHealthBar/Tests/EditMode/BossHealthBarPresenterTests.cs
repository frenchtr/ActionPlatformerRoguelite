using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.BossHealthBar;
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
            public int ShowCalls { get; private set; }

            public void AnimateTo(float percentage) => this.LastAnimated = percentage;
            public void SetTo(float percentage) => this.LastSet = percentage;
            public void SetName(string bossName) => this.LastName = bossName;

            public void Show(bool visible)
            {
                this.LastVisible = visible;
                this.ShowCalls++;
            }
        }

        private static FakeEntity CreateEntity(out Health health, float max = 100f)
        {
            var entity = new FakeEntity();
            health = new Health(entity, null, max);
            entity.Health = health;
            return entity;
        }

        private static BossHealthBarPresenter CreatePresenter(SignalBus bus, FakeView view)
        {
            var presenter = new BossHealthBarPresenter(view, bus);
            presenter.Initialize();
            return presenter;
        }

        private static void StartEncounter(SignalBus bus, IHasHealth boss, string name = "Boss")
        {
            bus.Publish(new BossEncounterStartedSignal { RoomId = "Boss", Boss = boss, BossName = name });
        }

        [Test]
        public void Initialize_KeepsBarHiddenUntilEncounterStarts()
        {
            var view = new FakeView();
            var presenter = CreatePresenter(new SignalBus(), view);

            Assert.That(view.ShowCalls, Is.EqualTo(0));
            presenter.Dispose();
        }

        [Test]
        public void EncounterStarted_SetsNameFillAndShowsBar()
        {
            var entity = CreateEntity(out var health);
            using var _ = health;
            health.TakeDamage(null, 25f, null);

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = CreatePresenter(bus, view);

            StartEncounter(bus, entity, "Crimson Warden");

            Assert.That(view.LastName, Is.EqualTo("Crimson Warden"));
            Assert.That(view.LastSet, Is.EqualTo(0.75f).Within(0.0001f));
            Assert.That(view.LastVisible, Is.True);
            presenter.Dispose();
        }

        [Test]
        public void DamagedSignal_BeforeEncounterStarts_IsIgnored()
        {
            var entity = CreateEntity(out var health);
            using var _ = health;

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = CreatePresenter(bus, view);

            bus.Publish(new DamagedSignal { Target = entity, Amount = 10f });

            Assert.That(view.LastAnimated, Is.EqualTo(-1f));
            presenter.Dispose();
        }

        [Test]
        public void DamagedSignal_AnimatesViewToHealthPercentage()
        {
            var entity = CreateEntity(out var health);
            using var _ = health;

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = CreatePresenter(bus, view);
            StartEncounter(bus, entity);

            health.TakeDamage(null, 38f, null);
            bus.Publish(new DamagedSignal { Target = entity, Amount = 38f });

            Assert.That(view.LastAnimated, Is.EqualTo(0.62f).Within(0.0001f));
            presenter.Dispose();
        }

        [Test]
        public void DamagedSignal_ForOtherEntity_IsIgnored()
        {
            var entity = CreateEntity(out var health);
            using var _ = health;
            var other = CreateEntity(out var otherHealth);
            using var __ = otherHealth;

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = CreatePresenter(bus, view);
            StartEncounter(bus, entity);

            bus.Publish(new DamagedSignal { Target = other, Amount = 10f });

            Assert.That(view.LastAnimated, Is.EqualTo(-1f));
            presenter.Dispose();
        }

        [Test]
        public void HealthResetSignal_SetsViewToFull()
        {
            var entity = CreateEntity(out var health);
            using var _ = health;

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = CreatePresenter(bus, view);
            StartEncounter(bus, entity);

            bus.Publish(new HealthResetSignal { Target = entity });

            Assert.That(view.LastSet, Is.EqualTo(1f));
            presenter.Dispose();
        }

        [Test]
        public void DiedSignal_HidesBar()
        {
            var entity = CreateEntity(out var health);
            using var _ = health;

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = CreatePresenter(bus, view);
            StartEncounter(bus, entity);

            bus.Publish(new DiedSignal { Target = entity });

            Assert.That(view.LastVisible, Is.False);
            presenter.Dispose();
        }

        [Test]
        public void RunEndedSignal_HidesBar()
        {
            var entity = CreateEntity(out var health);
            using var _ = health;

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = CreatePresenter(bus, view);
            StartEncounter(bus, entity);

            bus.Publish(new RunEndedSignal());

            Assert.That(view.LastVisible, Is.False);
            presenter.Dispose();
        }

        [Test]
        public void RunEndedSignal_WithoutActiveEncounter_DoesNothing()
        {
            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = CreatePresenter(bus, view);

            bus.Publish(new RunEndedSignal());

            Assert.That(view.ShowCalls, Is.EqualTo(0));
            presenter.Dispose();
        }

        [Test]
        public void Dispose_UnsubscribesFromSignals()
        {
            var entity = CreateEntity(out var health);
            using var _ = health;

            var bus = new SignalBus();
            var view = new FakeView();
            var presenter = CreatePresenter(bus, view);
            presenter.Dispose();

            StartEncounter(bus, entity);

            Assert.That(view.ShowCalls, Is.EqualTo(0));
        }
    }
}
