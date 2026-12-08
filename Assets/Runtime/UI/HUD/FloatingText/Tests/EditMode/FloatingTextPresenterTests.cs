using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.FloatingText;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.VitalRegen;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.FloatingText
{
    public class FloatingTextPresenterTests
    {
        [Test]
        public void Damaged_ShowsRoundedDigitsAsDamage()
        {
            var view = new FakeView();
            var target = new Target();
            var presenter = Presenter(view, out var bus, _ => new Vector2(4f, 8f));
            presenter.Initialize();

            bus.Publish(new DamagedSignal
            {
                Source = null,
                Target = target,
                Amount = 12.4f,
                Type = null,
            });

            Assert.That(view.Shows, Has.Count.EqualTo(1));
            Assert.That(view.Shows[0].Label, Is.EqualTo("12"));
            Assert.That(view.Shows[0].Label, Does.Not.StartWith("+"));
            Assert.That(view.Shows[0].Kind, Is.EqualTo(FloatingTextKind.Damage));
            Assert.That(view.Shows[0].Point, Is.EqualTo(new Vector2(4f, 8f)));
            presenter.Dispose();
        }

        [Test]
        public void Healed_ShowsTheSameDigitsAsHeal()
        {
            var view = new FakeView();
            var target = new Target();
            var presenter = Presenter(view, out var bus, _ => new Vector2(-2f, 3f));
            presenter.Initialize();

            bus.Publish(new HealedSignal
            {
                Source = new HealSource(),
                Target = target,
                Amount = 9.6f,
            });

            Assert.That(view.Shows, Has.Count.EqualTo(1));
            Assert.That(view.Shows[0].Label, Is.EqualTo("10"));
            Assert.That(view.Shows[0].Kind, Is.EqualTo(FloatingTextKind.Heal));
            presenter.Dispose();
        }

        [Test]
        public void Healed_FromVitalRegen_IsSkipped()
        {
            var view = new FakeView();
            var presenter = Presenter(view, out var bus, _ => Vector2.zero);
            presenter.Initialize();

            bus.Publish(new HealedSignal
            {
                Source = new RegenSource(),
                Target = new Target(),
                Amount = 4f,
            });

            Assert.That(view.Shows, Is.Empty);
            presenter.Dispose();
        }

        [Test]
        public void RoundedZero_IsSkipped()
        {
            var view = new FakeView();
            var presenter = Presenter(view, out var bus, _ => Vector2.one);
            presenter.Initialize();

            bus.Publish(new DamagedSignal
            {
                Target = new Target(),
                Amount = 0.2f,
            });
            bus.Publish(new HealedSignal
            {
                Source = new HealSource(),
                Target = new Target(),
                Amount = 0.4f,
            });

            Assert.That(view.Shows, Is.Empty);
            presenter.Dispose();
        }

        [Test]
        public void MissingProjection_IsSkipped()
        {
            var view = new FakeView();
            var presenter = Presenter(view, out var bus, _ => null);
            presenter.Initialize();

            bus.Publish(new DamagedSignal
            {
                Target = new Target(),
                Amount = 8f,
            });

            Assert.That(view.Shows, Is.Empty);
            presenter.Dispose();
        }

        [Test]
        public void HealthSpent_IsIgnored()
        {
            var view = new FakeView();
            var presenter = Presenter(view, out var bus, _ => Vector2.one);
            presenter.Initialize();

            bus.Publish(new HealthSpentSignal
            {
                Target = new Target(),
                Amount = 6f,
            });

            Assert.That(view.Shows, Is.Empty);
            presenter.Dispose();
        }

        [Test]
        public void Dispose_StopsFurtherPopups()
        {
            var view = new FakeView();
            var presenter = Presenter(view, out var bus, _ => Vector2.one);
            presenter.Initialize();
            presenter.Dispose();

            bus.Publish(new DamagedSignal
            {
                Target = new Target(),
                Amount = 5f,
            });

            Assert.That(view.Shows, Is.Empty);
        }

        private static FloatingTextPresenter Presenter(
            FakeView view,
            out SignalBus bus,
            System.Func<IHasHealth, Vector2?> project)
        {
            bus = new SignalBus();
            return new FloatingTextPresenter(view, bus, project);
        }

        private sealed class Target : IHasHealth
        {
            public IHealth Health => null;
        }

        private sealed class HealSource : IHealingSource
        {
        }

        private sealed class RegenSource : IVitalRegen, IHealingSource
        {
            public float HealthPerSecond => 1f;

            public float ManaPerSecond => 0f;

            public void AddHealthRegen(float amount)
            {
            }

            public void AddManaRegen(float amount)
            {
            }

            public void CaptureBaseline()
            {
            }

            public void ResetTuning()
            {
            }
        }

        private sealed class FakeView : IFloatingTextView
        {
            public List<Shown> Shows { get; } = new();

            public void Show(Vector2 canvasPoint, string label, FloatingTextKind kind)
            {
                this.Shows.Add(new Shown(canvasPoint, label, kind));
            }
        }

        private readonly struct Shown
        {
            public Shown(Vector2 point, string label, FloatingTextKind kind)
            {
                this.Point = point;
                this.Label = label;
                this.Kind = kind;
            }

            public Vector2 Point { get; }

            public string Label { get; }

            public FloatingTextKind Kind { get; }
        }
    }
}
