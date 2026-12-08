using System;
using System.Collections.Generic;
using System.Linq;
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
        public void Back_WhenAllowed_ClosesWithoutApplying_AndRequestsBack()
        {
            var view = new FakeView();
            var signalBus = new SignalBus();
            var recipient = new FakeHasHealth();
            var health = new Health(recipient, signalBus, 100f);
            recipient.Health = health;
            health.TakeDamage(null, 40f, null);

            var closeRequested = 0;
            var backRequested = 0;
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
                () => closeRequested++,
                onBackRequested: () => backRequested++);

            presenter.Initialize();
            presenter.OpenChoices(allowBack: true);
            Assert.IsTrue(view.LastBackAvailable);

            var current = health.Current.Value;
            var maximum = health.Maximum.Value;
            view.RaiseBack();

            Assert.IsFalse(presenter.IsOpen);
            Assert.IsFalse(view.IsVisible);
            Assert.AreEqual(0, closeRequested);
            Assert.AreEqual(1, backRequested);
            Assert.AreEqual(current, health.Current.Value);
            Assert.AreEqual(maximum, health.Maximum.Value);
            presenter.Dispose();
            health.Dispose();
        }

        [Test]
        public void Back_WhenNotAllowed_LeavesTheDraftOpen()
        {
            var view = new FakeView();
            var backRequested = 0;
            var pool = CreatePool(
                CreateOffering("Vital Surge", OfferingEffectType.Heal, 25f),
                CreateOffering("Iron Skin", OfferingEffectType.IncreaseMaximumHealth, 20f),
                CreateOffering("Second Wind", OfferingEffectType.Heal, 50f));
            var presenter = new OfferingMenuPresenter(
                view,
                new SignalBus(),
                pool,
                new FakeHost(new FakeHasHealth()),
                new System.Random(11),
                onBackRequested: () => backRequested++);

            presenter.Initialize();
            presenter.OpenChoices();
            Assert.IsFalse(view.LastBackAvailable);

            view.RaiseBack();

            Assert.IsTrue(presenter.IsOpen);
            Assert.AreEqual(0, backRequested);
            presenter.Dispose();
        }

        [Test]
        public void OpenChoices_WithNoRerolls_HidesRerollControls_AndIgnoresReroll()
        {
            var view = new FakeView();
            var pool = new ScriptedPool();
            var first = CreateOffering("A", OfferingEffectType.Heal, 10f);
            var second = CreateOffering("B", OfferingEffectType.Heal, 10f);
            var third = CreateOffering("C", OfferingEffectType.Heal, 10f);
            pool.Enqueue(first, second, third);
            var presenter = new OfferingMenuPresenter(
                view,
                new SignalBus(),
                pool,
                new FakeHost(new FakeHasHealth()),
                new System.Random(1),
                rerollsPerOffering: 0);

            presenter.Initialize();
            presenter.OpenChoices();

            Assert.That(view.LastRerollAvailable, Is.EqualTo(new[] { false, false, false }));
            view.RaiseReroll(1);
            Assert.That(pool.DrawCalls, Is.EqualTo(1));
            Assert.That(view.LastShown[1].Title, Is.EqualTo("B"));
            presenter.Dispose();
        }

        [Test]
        public void Reroll_ReplacesOnlySelectedCard_UntilSlotIsSpent()
        {
            var view = new FakeView();
            var pool = new ScriptedPool();
            var first = CreateOffering("A", OfferingEffectType.Heal, 10f);
            var second = CreateOffering("B", OfferingEffectType.Heal, 10f);
            var third = CreateOffering("C", OfferingEffectType.Heal, 10f);
            var replacement = CreateOffering("D", OfferingEffectType.Heal, 10f);
            var secondReplacement = CreateOffering("E", OfferingEffectType.Heal, 10f);
            var unused = CreateOffering("F", OfferingEffectType.Heal, 10f);
            pool.Enqueue(first, second, third);
            pool.Enqueue(replacement);
            pool.Enqueue(secondReplacement);
            pool.Enqueue(unused);
            var presenter = new OfferingMenuPresenter(
                view,
                new SignalBus(),
                pool,
                new FakeHost(new FakeHasHealth()),
                new System.Random(1),
                rerollsPerOffering: 2);

            presenter.Initialize();
            presenter.OpenChoices();
            Assert.That(view.LastRerollAvailable, Is.EqualTo(new[] { true, true, true }));

            view.RaiseReroll(1);
            Assert.That(view.LastShown[0].Title, Is.EqualTo("A"));
            Assert.That(view.LastShown[1].Title, Is.EqualTo("D"));
            Assert.That(view.LastShown[2].Title, Is.EqualTo("C"));
            Assert.That(view.LastRerollAvailable[1], Is.True);

            view.RaiseReroll(1);
            Assert.That(view.LastShown[1].Title, Is.EqualTo("E"));
            Assert.That(view.LastRerollAvailable[1], Is.False);
            var excluded = new HashSet<IOffering>(pool.LastExclude);
            Assert.IsTrue(excluded.Contains(second));
            Assert.IsTrue(excluded.Contains(replacement));

            view.RaiseReroll(1);
            Assert.That(view.LastShown[1].Title, Is.EqualTo("E"));
            Assert.That(pool.DrawCalls, Is.EqualTo(3));
            presenter.Dispose();
        }

        [Test]
        public void Reroll_WhenPoolIsEmpty_KeepsCardAndAllowance()
        {
            var view = new FakeView();
            var pool = new ScriptedPool();
            var first = CreateOffering("A", OfferingEffectType.Heal, 10f);
            var second = CreateOffering("B", OfferingEffectType.Heal, 10f);
            var third = CreateOffering("C", OfferingEffectType.Heal, 10f);
            var replacement = CreateOffering("D", OfferingEffectType.Heal, 10f);
            pool.Enqueue(first, second, third);
            pool.Enqueue();
            pool.Enqueue(replacement);
            var presenter = new OfferingMenuPresenter(
                view,
                new SignalBus(),
                pool,
                new FakeHost(new FakeHasHealth()),
                new System.Random(1),
                rerollsPerOffering: 1);

            presenter.Initialize();
            presenter.OpenChoices();
            view.RaiseReroll(0);
            Assert.That(view.LastShown[0].Title, Is.EqualTo("A"));
            Assert.That(view.LastRerollAvailable[0], Is.True);

            view.RaiseReroll(0);
            Assert.That(view.LastShown[0].Title, Is.EqualTo("D"));
            Assert.That(view.LastShown[1].Title, Is.EqualTo("B"));
            Assert.That(view.LastRerollAvailable[0], Is.False);
            presenter.Dispose();
        }

        [Test]
        public void OpenChoices_AfterClose_RestoresEachSlotsRerolls()
        {
            var view = new FakeView();
            var pool = new ScriptedPool();
            pool.Enqueue(
                CreateOffering("A", OfferingEffectType.Heal, 10f),
                CreateOffering("B", OfferingEffectType.Heal, 10f),
                CreateOffering("C", OfferingEffectType.Heal, 10f));
            pool.Enqueue(CreateOffering("D", OfferingEffectType.Heal, 10f));
            pool.Enqueue(
                CreateOffering("E", OfferingEffectType.Heal, 10f),
                CreateOffering("F", OfferingEffectType.Heal, 10f),
                CreateOffering("G", OfferingEffectType.Heal, 10f));
            var presenter = new OfferingMenuPresenter(
                view,
                new SignalBus(),
                pool,
                new FakeHost(new FakeHasHealth()),
                new System.Random(1),
                rerollsPerOffering: 1);

            presenter.Initialize();
            presenter.OpenChoices();
            view.RaiseReroll(2);
            Assert.That(view.LastRerollAvailable[2], Is.False);

            presenter.CloseChoices();
            presenter.OpenChoices();
            Assert.That(view.LastRerollAvailable, Is.EqualTo(new[] { true, true, true }));
            Assert.That(view.LastShown[0].Title, Is.EqualTo("E"));
            presenter.Dispose();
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
            Assert.AreEqual(view.LastShown[0].Title, taken.Value.Id);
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

        private sealed class ScriptedPool : IOfferingPool
        {
            private readonly Queue<IReadOnlyList<IOffering>> draws = new();

            public int DrawCalls { get; private set; }

            public IReadOnlyCollection<IOffering> LastExclude { get; private set; }

            public void Enqueue(params IOffering[] offerings)
            {
                this.draws.Enqueue(offerings ?? Array.Empty<IOffering>());
            }

            public IReadOnlyList<IOffering> Draw(
                int count,
                IOfferingHost host,
                System.Random random = null,
                IReadOnlyCollection<IOffering> exclude = null)
            {
                this.DrawCalls++;
                this.LastExclude = exclude;
                if (this.draws.Count == 0)
                {
                    return Array.Empty<IOffering>();
                }

                return this.draws.Dequeue();
            }
        }

        private sealed class FakeView : IOfferingMenuView
        {
            public event Action<int> OfferingChosen;

            public event Action<int> RerollChosen;

            public event Action BackChosen;

            public bool IsVisible { get; private set; }

            public bool LastBackAvailable { get; private set; }

            public IReadOnlyList<OfferingPresentation> LastShown { get; private set; } =
                Array.Empty<OfferingPresentation>();

            public IReadOnlyList<bool> LastRerollAvailable { get; private set; } =
                Array.Empty<bool>();

            public void Show(IReadOnlyList<OfferingPresentation> offerings)
            {
                this.LastShown = offerings.ToArray();
                this.IsVisible = true;
            }

            public void SetBackAvailable(bool available)
            {
                this.LastBackAvailable = available;
            }

            public void SetRerollAvailable(IReadOnlyList<bool> available)
            {
                this.LastRerollAvailable = available ?? Array.Empty<bool>();
            }

            public void ReplaceCard(int index, OfferingPresentation presentation, bool rerollAvailable)
            {
                var shown = this.LastShown.ToArray();
                shown[index] = presentation;
                this.LastShown = shown;
                var flags = this.LastRerollAvailable.ToArray();
                flags[index] = rerollAvailable;
                this.LastRerollAvailable = flags;
            }

            public void Hide()
            {
                this.IsVisible = false;
            }

            public void RaiseChosen(int index)
            {
                this.OfferingChosen?.Invoke(index);
            }

            public void RaiseReroll(int index)
            {
                this.RerollChosen?.Invoke(index);
            }

            public void RaiseBack()
            {
                this.BackChosen?.Invoke();
            }
        }
    }
}
