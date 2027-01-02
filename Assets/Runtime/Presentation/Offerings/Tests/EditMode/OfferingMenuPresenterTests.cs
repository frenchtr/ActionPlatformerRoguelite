using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Offerings;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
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
            var presenter = new OfferingMenuPresenter(view, new SignalBus(), pool, host, new System.Random(3), rewards: CreateRewards());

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
                () => closeRequested++, rewards: CreateRewards());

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
                CreateMaxHealth("Iron Skin", 20f),
                CreateOffering("Second Wind", OfferingEffectType.Heal, 50f));
            var presenter = new OfferingMenuPresenter(
                view,
                signalBus,
                pool,
                new FakeHost(recipient),
                new System.Random(11),
                () => closeRequested++, rewards: CreateRewards());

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
                CreateMaxHealth("Iron Skin", 20f),
                CreateOffering("Second Wind", OfferingEffectType.Heal, 50f),
                CreateMaxHealth("Fortify", 40f));
            var presenter = new OfferingMenuPresenter(
                view,
                signalBus,
                pool,
                new FakeHost(recipient),
                new System.Random(11),
                () => closeRequested++, rewards: CreateRewards());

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
                rerollsPerOffering: 0, rewards: CreateRewards());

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
                rerollsPerOffering: 2, rewards: CreateRewards());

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
            Assert.IsTrue(Excludes(pool.LastExclude, second));
            Assert.IsTrue(Excludes(pool.LastExclude, replacement));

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
                rerollsPerOffering: 1, rewards: CreateRewards());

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
                rerollsPerOffering: 1, rewards: CreateRewards());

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
            var healView = new FakeView();
            var healBus = new SignalBus();
            var healGrants = 0;
            OfferingResolvedSignal? healResolved = null;
            healBus.Subscribe<BoonGrantedSignal>(_ => healGrants++);
            healBus.Subscribe<OfferingResolvedSignal>(signal => healResolved = signal);
            var heal = CreateOffering("Vital Surge", OfferingEffectType.Heal, 25f);
            var healPool = new ScriptedPool();
            healPool.Enqueue(heal, CreateOffering("Mending", OfferingEffectType.Heal, 10f), CreateOffering("Second Wind", OfferingEffectType.Heal, 50f));
            var healPresenter = new OfferingMenuPresenter(
                healView,
                healBus,
                healPool,
                new FakeHost(new FakeHasHealth()),
                new System.Random(1), rewards: CreateRewards());

            healPresenter.Initialize();
            healPresenter.OpenChoices();
            healView.RaiseChosen(0);

            Assert.AreEqual(0, healGrants);
            Assert.IsTrue(healResolved.HasValue);
            Assert.IsFalse(healResolved.Value.GrantedBoon);
            healPresenter.Dispose();

            var view = new FakeView();
            var signalBus = new SignalBus();
            BoonGrantedSignal? taken = null;
            OfferingResolvedSignal? resolved = null;
            signalBus.Subscribe<BoonGrantedSignal>(signal => taken = signal);
            signalBus.Subscribe<OfferingResolvedSignal>(signal => resolved = signal);
            var boon = CreateBoon("Iron Skin", "Iron Skin description");
            var pool = new ScriptedPool();
            pool.EnqueueChoices(
                OfferingChoice.FromBoon(boon),
                OfferingChoice.FromHeal(CreateOffering("Mending", OfferingEffectType.Heal, 10f)),
                OfferingChoice.FromHeal(CreateOffering("Second Wind", OfferingEffectType.Heal, 50f)));
            var presenter = new OfferingMenuPresenter(
                view,
                signalBus,
                pool,
                new FakeHost(new FakeHasHealth()),
                new System.Random(1), rewards: CreateRewards());

            presenter.Initialize();
            presenter.OpenChoices();
            view.RaiseChosen(0);

            Assert.IsTrue(taken.HasValue);
            Assert.AreEqual(view.LastShown[0].Title, taken.Value.Id);
            Assert.AreEqual(view.LastShown[0].Title, taken.Value.DisplayName);
            Assert.AreEqual(view.LastShown[0].Description, taken.Value.Description);
            Assert.AreEqual(RunChoiceSource.Offering, taken.Value.Source);
            Assert.IsTrue(resolved.HasValue);
            Assert.IsTrue(resolved.Value.GrantedBoon);
            presenter.Dispose();
        }

        private static RewardService CreateRewards()
        {
            return ScriptableObject.CreateInstance<RewardService>();
        }

        private static HealOffering CreateOffering(string displayName, OfferingEffectType type, float amount)
        {
            var offering = ScriptableObject.CreateInstance<HealOffering>();
            offering.name = displayName;
            SetField(offering, "displayName", displayName);
            SetField(offering, "description", $"{displayName} description");
            SetField(offering, "effectType", type);
            SetField(offering, "amount", amount);
            return offering;
        }

        private static bool Excludes(IReadOnlyCollection<OfferingChoice> exclude, UnityEngine.Object asset)
        {
            if (exclude == null || asset == null)
            {
                return false;
            }

            foreach (var choice in exclude)
            {
                if (choice != null && ReferenceEquals(choice.Asset, asset))
                {
                    return true;
                }
            }

            return false;
        }

        private static BoonTemplate CreateMaxHealth(string displayName, float amount)
        {
            var modify = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
            SetField(modify, "statTarget", EffectStatTarget.MaximumHealth);
            SetField(modify, "mode", ModifierStackingMode.Additive);
            SetField(modify, "value", amount);
            var offering = ScriptableObject.CreateInstance<BoonTemplate>();
            offering.name = displayName;
            SetField(offering, "kind", BoonKind.MaxHealth);
            SetField(offering, "effects", new EffectTemplate[] { modify });
            return offering;
        }

        private static NamedBoon CreateBoon(string displayName, string description)
        {
            var boon = ScriptableObject.CreateInstance<NamedBoon>();
            boon.name = displayName;
            boon.DescriptionText = description;
            return boon;
        }

        private static IOfferingPool CreatePool(params ScriptableObject[] offerings)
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

        private sealed class FakeHost : IRunHost
        {
            private readonly IHasHealth health;
            private readonly BoonInstanceSet instances = new();

            public FakeHost(IHasHealth health)
            {
                this.health = health;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.health is T typed)
                {
                    capability = typed;
                    return true;
                }

                if (this.instances is T stored)
                {
                    capability = stored;
                    return true;
                }

                capability = null;
                return false;
            }
        }

        private sealed class NamedBoon : ScriptableObject, IBoon
        {
            public string DescriptionText = string.Empty;

            public string Id => this.name;

            public string DisplayName => this.name;

            public string Description => this.DescriptionText;

            public Sprite Icon => null;

            public BoonKind Kind => BoonKind.StatUpgrade;

            public IReadOnlyList<BuildTag> Tags => Array.Empty<BuildTag>();

            public bool CanApply(IRunHost host) => true;

            public void Apply(IRunHost host)
            {
            }
        }

        private sealed class ScriptedPool : IOfferingPool
        {
            private readonly Queue<IReadOnlyList<OfferingChoice>> draws = new();

            public int DrawCalls { get; private set; }

            public IReadOnlyCollection<OfferingChoice> LastExclude { get; private set; }

            public void Enqueue(params HealOffering[] offerings)
            {
                if (offerings == null || offerings.Length == 0)
                {
                    this.draws.Enqueue(Array.Empty<OfferingChoice>());
                    return;
                }

                var choices = new OfferingChoice[offerings.Length];
                for (var i = 0; i < offerings.Length; i++)
                {
                    choices[i] = OfferingChoice.FromHeal(offerings[i]);
                }

                this.draws.Enqueue(choices);
            }

            public void EnqueueChoices(params OfferingChoice[] offerings)
            {
                this.draws.Enqueue(offerings ?? Array.Empty<OfferingChoice>());
            }

            public IReadOnlyList<OfferingChoice> Draw(
                int count,
                IRunHost host,
                System.Random random = null,
                IReadOnlyCollection<OfferingChoice> exclude = null)
            {
                this.DrawCalls++;
                this.LastExclude = exclude;
                if (this.draws.Count == 0)
                {
                    return Array.Empty<OfferingChoice>();
                }

                return this.draws.Dequeue();
            }
        }

        private sealed class FakeView : IOfferingMenuView
        {
            public event Action<int> OfferingChosen;

            public event Action<int> RerollChosen;

            public bool IsVisible { get; private set; }

            public IReadOnlyList<OfferingPresentation> LastShown { get; private set; } =
                Array.Empty<OfferingPresentation>();

            public IReadOnlyList<bool> LastRerollAvailable { get; private set; } =
                Array.Empty<bool>();

            public void Show(IReadOnlyList<OfferingPresentation> offerings)
            {
                this.LastShown = offerings.ToArray();
                this.IsVisible = true;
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
        }
    }
}
