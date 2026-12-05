using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.Offering
{
    public class OfferingMenuPresenterTests
    {
        [Test]
        public void OpenChoices_ShowsThreeOfferings_FromPool()
        {
            var view = new FakeView();
            var pool = CreatePool(
                CreateOffering("A", OfferingEffectType.Heal, 10f),
                CreateOffering("B", OfferingEffectType.Heal, 10f),
                CreateOffering("C", OfferingEffectType.Heal, 10f),
                CreateOffering("D", OfferingEffectType.Heal, 10f),
                CreateOffering("E", OfferingEffectType.Heal, 10f));
            var host = new FakeHost(new FakeHasHealth());
            var presenter = new OfferingMenuPresenter(view, new SignalBus(), pool, host, new System.Random(3));

            presenter.Initialize();
            presenter.OpenChoices();

            Assert.IsTrue(presenter.IsOpen);
            Assert.IsTrue(view.IsVisible);
            Assert.AreEqual(3, view.LastShown.Count);
            presenter.Dispose();
        }

        [Test]
        public void OpenChoices_WithNullHost_RequestsClose_AndDoesNotOpen()
        {
            var view = new FakeView();
            var closeRequested = 0;
            var pool = CreatePool(
                CreateOffering("A", OfferingEffectType.Heal, 10f),
                CreateOffering("B", OfferingEffectType.Heal, 10f),
                CreateOffering("C", OfferingEffectType.Heal, 10f));
            var presenter = new OfferingMenuPresenter(
                view,
                new SignalBus(),
                pool,
                host: null,
                new System.Random(3),
                () => closeRequested++);

            presenter.Initialize();
            presenter.OpenChoices();

            Assert.IsFalse(presenter.IsOpen);
            Assert.IsFalse(view.IsVisible);
            Assert.AreEqual(1, closeRequested);
            presenter.Dispose();
        }

        [Test]
        public void TryPick_AppliesChoiceAndCloses()
        {
            var view = new FakeView();
            var signalBus = new SignalBus();
            var recipient = new FakeHasHealth();
            var health = new Health(recipient, signalBus, 100f);
            recipient.Health = health;
            health.TakeDamage(null, 40f, null);

            var closeRequested = 0;
            var pool = CreatePool(
                CreateOffering("Vital Surge", OfferingEffectType.Heal, 25f),
                CreateOffering("Iron Skin", OfferingEffectType.IncreaseMaximumHealth, 20f),
                CreateOffering("Second Wind", OfferingEffectType.Heal, 50f));
            var presenter = new OfferingMenuPresenter(
                view,
                signalBus,
                pool,
                new FakeHost(recipient),
                new System.Random(11),
                () => closeRequested++);

            presenter.Initialize();
            presenter.OpenChoices();
            Assert.IsTrue(presenter.IsOpen);
            Assert.That(presenter.TryPick(0), Is.True);
            Assert.IsFalse(presenter.IsOpen);
            Assert.AreEqual(1, closeRequested);
            presenter.Dispose();
        }

        [Test]
        public void ChoosingOffering_AppliesUpgrade_RequestsClose()
        {
            var view = new FakeView();
            var signalBus = new SignalBus();
            var recipient = new FakeHasHealth();
            var health = new Health(recipient, signalBus, 100f);
            recipient.Health = health;
            health.TakeDamage(null, 40f, null);

            var closeRequested = 0;
            var pool = CreatePool(
                CreateOffering("Vital Surge", OfferingEffectType.Heal, 25f),
                CreateOffering("Iron Skin", OfferingEffectType.IncreaseMaximumHealth, 20f),
                CreateOffering("Second Wind", OfferingEffectType.Heal, 50f),
                CreateOffering("Fortify", OfferingEffectType.IncreaseMaximumHealth, 40f));
            var presenter = new OfferingMenuPresenter(
                view,
                signalBus,
                pool,
                new FakeHost(recipient),
                new System.Random(11),
                () => closeRequested++);

            presenter.Initialize();
            presenter.OpenChoices();

            var beforeCurrent = health.Current.Value;
            var beforeMaximum = health.Maximum.Value;
            view.RaiseChosen(0);

            Assert.IsFalse(presenter.IsOpen);
            Assert.IsFalse(view.IsVisible);
            Assert.AreEqual(1, closeRequested);
            Assert.IsTrue(
                health.Current.Value > beforeCurrent || health.Maximum.Value > beforeMaximum,
                "Choosing an offering should change health current and/or maximum.");
            presenter.Dispose();
            health.Dispose();
        }


        [Test]
        public void ChoosingOffering_PublishesTakenSignalPayload()
        {
            var view = new FakeView();
            var signalBus = new SignalBus();
            OfferingTakenSignal? taken = null;
            signalBus.Subscribe<OfferingTakenSignal>(signal => taken = signal);
            var pool = CreatePool(
                CreateOffering("Vital Surge", OfferingEffectType.Heal, 25f),
                CreateOffering("Iron Skin", OfferingEffectType.IncreaseMaximumHealth, 20f),
                CreateOffering("Second Wind", OfferingEffectType.Heal, 50f),
                CreateOffering("Fortify", OfferingEffectType.IncreaseMaximumHealth, 40f));
            var presenter = new OfferingMenuPresenter(
                view,
                signalBus,
                pool,
                new FakeHost(new FakeHasHealth()),
                new System.Random(11));

            presenter.Initialize();
            presenter.OpenChoices();
            view.RaiseChosen(0);

            Assert.IsTrue(taken.HasValue);
            Assert.AreEqual(view.LastShown[0].Title, taken.Value.DisplayName);
            Assert.AreEqual(view.LastShown[0].Description, taken.Value.Description);
            Assert.AreEqual(RunChoiceSource.Offering, taken.Value.Source);
            presenter.Dispose();
        }

        private static OfferingDefinition CreateOffering(string displayName, OfferingEffectType type, float amount)
        {
            var offering = ScriptableObject.CreateInstance<OfferingDefinition>();
            offering.name = displayName;
            SetField(offering, "displayName", displayName);
            SetField(offering, "description", $"{displayName} description");
            SetField(offering, "effectType", type);
            SetField(offering, "amount", amount);
            return offering;
        }

        private static IOfferingPool CreatePool(params OfferingDefinition[] offerings)
        {
            var provider = ScriptableObject.CreateInstance<OfferingPool>();
            SetField(provider, "offerings", offerings);
            var pool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            SetField(pool, "providers", new ScriptableObject[] { provider });
            return pool;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health { get; set; }
        }

        private sealed class FakeHost : IOfferingHost
        {
            private readonly IHasHealth health;

            public FakeHost(IHasHealth health)
            {
                this.health = health;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                capability = this.health as T;
                return capability != null;
            }
        }

        private sealed class FakeView : IOfferingMenuView
        {
            public event Action<int> OfferingChosen;

            public bool IsVisible { get; private set; }

            public IReadOnlyList<OfferingPresentation> LastShown { get; private set; } =
                Array.Empty<OfferingPresentation>();

            public void Show(IReadOnlyList<OfferingPresentation> offerings)
            {
                this.LastShown = offerings;
                this.IsVisible = true;
            }

            public void Hide()
            {
                this.IsVisible = false;
            }

            public void RaiseChosen(int index)
            {
                this.OfferingChosen?.Invoke(index);
            }
        }
    }
}
