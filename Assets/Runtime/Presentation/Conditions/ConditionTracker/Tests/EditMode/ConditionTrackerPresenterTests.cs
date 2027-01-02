using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Conditions.ConditionTracker;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class ConditionTrackerPresenterTests
    {
        [Test]
        public void Initialize_EmptyBank_ShowsNoIcons()
        {
            var bank = new FakeBank();
            var view = new FakeView();
            var presenter = new ConditionTrackerPresenter(view, new SignalBus(), bank);

            presenter.Initialize();

            Assert.AreEqual(0, view.Positive.Count);
            Assert.AreEqual(0, view.Negative.Count);
            presenter.Dispose();
        }

        [Test]
        public void Changed_SplitsPositiveAndNegative()
        {
            var bank = new FakeBank();
            bank.Items.Add(Condition("haste", ConditionPolarity.Positive, 2f));
            bank.Items.Add(Condition("burn", ConditionPolarity.Negative, 1f));
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new ConditionTrackerPresenter(view, bus, bank);
            presenter.Initialize();

            bus.Publish(new ConditionBankChangedSignal { Bank = bank });

            Assert.AreEqual("haste", view.Positive[0].Id);
            Assert.AreEqual("haste", view.Positive[0].Title);
            Assert.AreEqual("burn", view.Negative[0].Id);
            presenter.Dispose();
        }

        [Test]
        public void Changed_GroupsSameId_UsingSoonestRemaining()
        {
            var haste = Template("haste", ConditionPolarity.Positive);
            var bank = new FakeBank();
            bank.Items.Add(new FakeCondition { Template = haste, Time = 2.5f });
            bank.Items.Add(new FakeCondition { Template = haste, Time = 0.4f });
            var view = new FakeView();
            var presenter = new ConditionTrackerPresenter(view, new SignalBus(), bank);

            presenter.Initialize();

            Assert.AreEqual(1, view.Positive.Count);
            Assert.AreEqual(2, view.Positive[0].StackCount);
            Assert.AreEqual(0.4f, view.Positive[0].RemainingDuration, 0.0001f);
            presenter.Dispose();
        }

        [Test]
        public void Changed_KeepsFirstSeenOrder_AfterEarliestInstanceEnds()
        {
            var haste = Template("haste", ConditionPolarity.Positive);
            var ward = Template("ward", ConditionPolarity.Positive);
            var firstHaste = new FakeCondition { Template = haste, Time = 2f };
            var wardCondition = new FakeCondition { Template = ward, Time = 2f };
            var laterHaste = new FakeCondition { Template = haste, Time = 0.4f };
            var bank = new FakeBank();
            bank.Items.Add(firstHaste);
            bank.Items.Add(wardCondition);
            bank.Items.Add(laterHaste);
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new ConditionTrackerPresenter(view, bus, bank);
            presenter.Initialize();

            bank.Items.Remove(firstHaste);
            bus.Publish(new ConditionBankChangedSignal { Bank = bank });

            Assert.AreEqual(2, view.Positive.Count);
            Assert.AreEqual("haste", view.Positive[0].Id);
            Assert.AreEqual(1, view.Positive[0].StackCount);
            Assert.AreEqual(0.4f, view.Positive[0].RemainingDuration, 0.0001f);
            Assert.AreEqual("ward", view.Positive[1].Id);
            presenter.Dispose();
        }

        [Test]
        public void Changed_RefreshUpdatesRemaining()
        {
            var condition = Condition("haste", ConditionPolarity.Positive, 0.2f);
            var bank = new FakeBank();
            bank.Items.Add(condition);
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new ConditionTrackerPresenter(view, bus, bank);
            presenter.Initialize();

            condition.Time = 3f;
            bus.Publish(new ConditionBankChangedSignal { Bank = bank });

            Assert.AreEqual(3f, view.Positive[0].RemainingDuration, 0.0001f);
            presenter.Dispose();
        }

        [Test]
        public void Changed_OneExpiry_DropsStackCount()
        {
            var haste = Template("haste", ConditionPolarity.Positive);
            var bank = new FakeBank();
            var first = new FakeCondition { Template = haste, Time = 1f };
            var second = new FakeCondition { Template = haste, Time = 2f };
            bank.Items.Add(first);
            bank.Items.Add(second);
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new ConditionTrackerPresenter(view, bus, bank);
            presenter.Initialize();

            bank.Items.Remove(first);
            bus.Publish(new ConditionBankChangedSignal { Bank = bank });

            Assert.AreEqual(1, view.Positive.Count);
            Assert.AreEqual(1, view.Positive[0].StackCount);
            Assert.AreEqual(2f, view.Positive[0].RemainingDuration, 0.0001f);
            presenter.Dispose();
        }

        [Test]
        public void Changed_LastExpiry_RemovesIcon()
        {
            var condition = Condition("haste", ConditionPolarity.Positive, 1f);
            var bank = new FakeBank();
            bank.Items.Add(condition);
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new ConditionTrackerPresenter(view, bus, bank);
            presenter.Initialize();

            bank.Items.Remove(condition);
            bus.Publish(new ConditionBankChangedSignal { Bank = bank });

            Assert.AreEqual(0, view.Positive.Count);
            presenter.Dispose();
        }

        [Test]
        public void Changed_HiddenTemplate_OmitsThatIcon()
        {
            var bank = new FakeBank();
            bank.Items.Add(Condition("barrier", ConditionPolarity.Positive, 2f, hidden: true));
            bank.Items.Add(Condition("haste", ConditionPolarity.Positive, 1f));
            bank.Items.Add(Condition("curse", ConditionPolarity.Negative, 1f, hidden: true));
            var view = new FakeView();
            var presenter = new ConditionTrackerPresenter(view, new SignalBus(), bank);

            presenter.Initialize();

            Assert.AreEqual(1, view.Positive.Count);
            Assert.AreEqual("haste", view.Positive[0].Id);
            Assert.AreEqual(0, view.Negative.Count);
            presenter.Dispose();
        }

        [Test]
        public void Changed_IgnoresADifferentBank()
        {
            var bank = new FakeBank();
            bank.Items.Add(Condition("haste", ConditionPolarity.Positive, 2f));
            var other = new FakeBank();
            other.Items.Add(Condition("burn", ConditionPolarity.Negative, 1f));
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new ConditionTrackerPresenter(view, bus, bank);
            presenter.Initialize();
            var showsAfterInitialize = view.ShowCount;

            bus.Publish(new ConditionBankChangedSignal { Bank = other });

            Assert.AreEqual(showsAfterInitialize, view.ShowCount);
            Assert.AreEqual(1, view.Positive.Count);
            Assert.AreEqual(0, view.Negative.Count);
            presenter.Dispose();
        }

        private static FakeCondition Condition(
            string id,
            ConditionPolarity polarity,
            float remaining,
            bool hidden = false)
        {
            return new FakeCondition
            {
                Template = Template(id, polarity, hidden),
                Time = remaining,
            };
        }

        private static FakeTemplate Template(string id, ConditionPolarity polarity, bool hidden = false)
        {
            return new FakeTemplate
            {
                Id = id,
                Polarity = polarity,
                Hidden = hidden,
                Duration = 3f,
            };
        }

        private sealed class FakeTemplate : IConditionTemplate
        {
            public string Id { get; set; }

            public string DisplayName => this.Id;

            public string Description => string.Empty;

            public ConditionPolarity Polarity { get; set; }

            public Sprite Icon => null;

            public bool Hidden { get; set; }

            public float Duration { get; set; }

            public float TickInterval => 1f;

            public int MaxStacks => 5;

            public ConditionStackRefreshMode StackRefreshMode => ConditionStackRefreshMode.RefreshAll;

            public ConditionDispelStackMode DispelStackMode => ConditionDispelStackMode.One;

            public bool PersistsUntilRemoved => false;

            public ICondition Create(
                object source,
                GameObject originator,
                IConditionBank bank,
                float magnitude)
            {
                return null;
            }
        }

        private sealed class FakeCondition : ICondition
        {
            public IConditionTemplate Template { get; set; }

            public object Source => null;

            public GameObject Originator => null;

            public float Magnitude { get; set; } = 1f;

            public float Time { get; set; }

            public void Apply(ConditionContext context)
            {
            }

            public void Tick(ConditionContext context)
            {
            }

            public void Expire(ConditionContext context)
            {
            }

            public void Dispel(ConditionContext context)
            {
            }

            public void Remove(ConditionContext context)
            {
            }
        }

        private sealed class FakeBank : IConditionBank
        {
            public List<ICondition> Items { get; } = new();

            public IReadOnlyList<ICondition> Conditions => this.Items;

            public ICondition Apply(
                IConditionTemplate template,
                object source,
                GameObject originator,
                float magnitude = 1f)
            {
                return null;
            }

            public bool Remove(ICondition condition)
            {
                return this.Items.Remove(condition);
            }

            public bool Dispel(ICondition condition)
            {
                return this.Remove(condition);
            }

            public void Clear()
            {
                this.Items.Clear();
            }

            public void Tick(float deltaTime)
            {
            }

            public int Count(IConditionTemplate template)
            {
                var count = 0;
                for (var i = 0; i < this.Items.Count; i++)
                {
                    if (ReferenceEquals(this.Items[i].Template, template))
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        private sealed class FakeView : IConditionTrackerView
        {
            public IReadOnlyList<ConditionIconState> Positive { get; private set; } =
                new List<ConditionIconState>();

            public IReadOnlyList<ConditionIconState> Negative { get; private set; } =
                new List<ConditionIconState>();

            public int ShowCount { get; private set; }

            public void Show(IReadOnlyList<ConditionIconState> positive, IReadOnlyList<ConditionIconState> negative)
            {
                this.Positive = positive;
                this.Negative = negative;
                this.ShowCount++;
            }
        }
    }
}
