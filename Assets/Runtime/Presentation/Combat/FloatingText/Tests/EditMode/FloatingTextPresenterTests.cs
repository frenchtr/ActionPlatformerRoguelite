using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.FloatingText;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.VitalRegen;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Combat.FloatingText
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
            Assert.That(view.Shows[0].Style, Is.SameAs(this.damage));
            Assert.That(view.Shows[0].Point, Is.EqualTo(new Vector2(4f, 8f)));
            Assert.That(view.Shows[0].StackKey, Is.SameAs(target));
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
            Assert.That(view.Shows[0].Style, Is.SameAs(this.heal));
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

        [Test]
        public void MissingStyle_IsSkipped()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var heal = ScriptableObject.CreateInstance<FloatingTextStyle>();
            var presenter = new FloatingTextPresenter(view, bus, _ => Vector2.one, null, heal);
            presenter.Initialize();

            bus.Publish(new DamagedSignal
            {
                Target = new Target(),
                Amount = 5f,
            });
            bus.Publish(new HealedSignal
            {
                Source = new HealSource(),
                Target = new Target(),
                Amount = 3f,
            });

            Assert.That(view.Shows, Has.Count.EqualTo(1));
            Assert.That(view.Shows[0].Style, Is.SameAs(heal));
            presenter.Dispose();
            Object.DestroyImmediate(heal);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.damage != null)
            {
                Object.DestroyImmediate(this.damage);
            }

            if (this.heal != null)
            {
                Object.DestroyImmediate(this.heal);
            }
        }

        private FloatingTextStyle damage;
        private FloatingTextStyle heal;

        private FloatingTextPresenter Presenter(
            FakeView view,
            out SignalBus bus,
            System.Func<IHasHealth, Vector2?> project)
        {
            bus = new SignalBus();
            this.damage = ScriptableObject.CreateInstance<FloatingTextStyle>();
            this.heal = ScriptableObject.CreateInstance<FloatingTextStyle>();
            return new FloatingTextPresenter(view, bus, project, this.damage, this.heal);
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

            public void Show(Vector2 canvasPoint, string label, FloatingTextStyle style, object stackKey)
            {
                this.Shows.Add(new Shown(canvasPoint, label, style, stackKey));
            }
        }

        private readonly struct Shown
        {
            public Shown(Vector2 point, string label, FloatingTextStyle style, object stackKey)
            {
                this.Point = point;
                this.Label = label;
                this.Style = style;
                this.StackKey = stackKey;
            }

            public Vector2 Point { get; }

            public string Label { get; }

            public FloatingTextStyle Style { get; }

            public object StackKey { get; }
        }
    }
}
