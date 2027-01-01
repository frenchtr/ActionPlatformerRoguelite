using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Conditions
{
    public class ConditionBankTests
    {
        [Test]
        public void Apply_CreatesStack_AndRunsOnApplied()
        {
            using var fixture = new Fixture();
            var applied = fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root);

            Assert.AreSame(applied, fixture.Bank.Conditions[0]);
            Assert.AreEqual(1, fixture.Bank.Count(fixture.Template));
            Assert.AreEqual(1f, applied.Magnitude, 0.001f);
            Assert.AreSame(fixture.Root, applied.Originator);
            Assert.AreEqual(10f, fixture.Move.MoveSpeed.Value, 0.001f);
        }

        [Test]
        public void Apply_RefreshAll_ResetsAllStackTimes()
        {
            using var fixture = new Fixture();
            fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root);
            fixture.Bank.Conditions[0].Time = 0.5f;

            fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root);

            Assert.AreEqual(2, fixture.Bank.Count(fixture.Template));
            Assert.AreEqual(3f, fixture.Bank.Conditions[0].Time, 0.001f);
            Assert.AreEqual(3f, fixture.Bank.Conditions[1].Time, 0.001f);
            Assert.AreEqual(12f, fixture.Move.MoveSpeed.Value, 0.001f);
        }

        [Test]
        public void Apply_Independent_KeepsEachStackTimeAndMagnitude()
        {
            using var fixture = new Fixture();
            SetField(fixture.Template, "stackRefreshMode", ConditionStackRefreshMode.Independent);

            var first = fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root, 4f);
            fixture.Bank.Tick(1f);
            var second = fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root, 7f);

            Assert.AreEqual(2, fixture.Bank.Count(fixture.Template));
            Assert.AreNotSame(first, second);
            Assert.AreEqual(2f, first.Time, 0.001f);
            Assert.AreEqual(3f, second.Time, 0.001f);
            Assert.AreEqual(4f, first.Magnitude, 0.001f);
            Assert.AreEqual(7f, second.Magnitude, 0.001f);
            Assert.AreEqual(12f, fixture.Move.MoveSpeed.Value, 0.001f);
        }

        [Test]
        public void Apply_AtMaxStacks_ReturnsWinnerWithoutExceedingCap()
        {
            using var fixture = new Fixture();
            ICondition first = null;
            for (var i = 0; i < 5; i++)
            {
                var applied = fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root);
                if (i == 0)
                {
                    first = applied;
                }
            }

            fixture.Bank.Conditions[0].Time = 0.25f;
            var winner = fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root);

            Assert.AreSame(first, winner);
            Assert.AreEqual(5, fixture.Bank.Count(fixture.Template));
            Assert.AreEqual(3f, fixture.Bank.Conditions[0].Time, 0.001f);
            Assert.AreEqual(18f, fixture.Move.MoveSpeed.Value, 0.001f);
        }

        [Test]
        public void Apply_NullTemplate_ReturnsNull()
        {
            using var fixture = new Fixture();
            Assert.IsNull(fixture.Bank.Apply(null, fixture.Root, fixture.Root));
        }

        [Test]
        public void Tick_ExpiresCondition_RunsExpiredThenRemoved_AndClearsSpeed()
        {
            using var fixture = new Fixture();
            fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root);
            Assert.AreEqual(10f, fixture.Move.MoveSpeed.Value, 0.001f);

            fixture.Bank.Tick(3.1f);

            Assert.AreEqual(0, fixture.Bank.Conditions.Count);
            Assert.AreEqual(8f, fixture.Move.MoveSpeed.Value, 0.001f);
            Assert.AreEqual(1, fixture.ExpiredCalls);
            Assert.AreEqual(0, fixture.DispelledCalls);
            Assert.AreEqual(1, fixture.RemovedCalls);
        }

        [Test]
        public void Tick_UsesBankCadence_AndDoesNotTickBeforeInterval()
        {
            using var fixture = new Fixture();
            fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root);

            fixture.Bank.Tick(0.4f);
            Assert.AreEqual(0, fixture.TickedCalls);

            fixture.Bank.Tick(0.6f);
            Assert.AreEqual(1, fixture.TickedCalls);
            Assert.AreEqual(2f, fixture.Bank.Conditions[0].Time, 0.001f);
        }

        [Test]
        public void Apply_PublishesOneSignalForThatBank()
        {
            using var fixture = new Fixture();
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            SetField(fixture.Bank, "signalBus", bus);

            var count = 0;
            IConditionBank seen = null;
            ((ISignalBus)bus).Subscribe<ConditionBankChangedSignal>(signal =>
            {
                count++;
                seen = signal.Bank;
            });

            fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root);

            Assert.AreEqual(1, count);
            Assert.AreSame(fixture.Bank, seen);
            Object.DestroyImmediate(bus);
        }

        [Test]
        public void Remove_Forced_RunsOnRemovedOnly()
        {
            using var fixture = new Fixture();
            fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root);
            var condition = fixture.Bank.Conditions[0];

            Assert.IsTrue(fixture.Bank.Remove(condition));
            Assert.AreEqual(0, fixture.ExpiredCalls);
            Assert.AreEqual(0, fixture.DispelledCalls);
            Assert.AreEqual(1, fixture.RemovedCalls);
            Assert.AreEqual(8f, fixture.Move.MoveSpeed.Value, 0.001f);
        }

        [Test]
        public void Dispel_RunsDispelledThenRemoved_AndSkipsExpired()
        {
            using var fixture = new Fixture();
            fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root);
            var condition = fixture.Bank.Conditions[0];

            Assert.IsTrue(fixture.Bank.Dispel(condition));
            Assert.AreEqual(0, fixture.Bank.Conditions.Count);
            Assert.AreEqual(0, fixture.ExpiredCalls);
            Assert.AreEqual(1, fixture.DispelledCalls);
            Assert.AreEqual(1, fixture.RemovedCalls);
            Assert.AreEqual(8f, fixture.Move.MoveSpeed.Value, 0.001f);
        }

        [Test]
        public void Dispel_One_RemovesOnlyTheNamedStack()
        {
            using var fixture = new Fixture();
            SetField(fixture.Template, "dispelStackMode", ConditionDispelStackMode.One);
            var first = fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root);
            var second = fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root);

            Assert.IsTrue(fixture.Bank.Dispel(first));
            Assert.AreEqual(1, fixture.Bank.Count(fixture.Template));
            Assert.AreSame(second, fixture.Bank.Conditions[0]);
            Assert.AreEqual(1, fixture.DispelledCalls);
            Assert.AreEqual(1, fixture.RemovedCalls);
            Assert.AreEqual(10f, fixture.Move.MoveSpeed.Value, 0.001f);
        }

        [Test]
        public void Dispel_All_RemovesTheWholeStackGroup_DispelledThenRemoved()
        {
            using var fixture = new Fixture();
            SetField(fixture.Template, "dispelStackMode", ConditionDispelStackMode.All);
            fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root);
            fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root);
            var named = fixture.Bank.Conditions[0];

            Assert.IsTrue(fixture.Bank.Dispel(named));
            Assert.AreEqual(0, fixture.Bank.Count(fixture.Template));
            Assert.AreEqual(0, fixture.ExpiredCalls);
            Assert.AreEqual(2, fixture.DispelledCalls);
            Assert.AreEqual(2, fixture.RemovedCalls);
            Assert.AreEqual(8f, fixture.Move.MoveSpeed.Value, 0.001f);
        }

        [Test]
        public void Clear_RunsOnRemovedOnly()
        {
            using var fixture = new Fixture();
            fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root);

            fixture.Bank.Clear();

            Assert.AreEqual(0, fixture.Bank.Conditions.Count);
            Assert.AreEqual(0, fixture.ExpiredCalls);
            Assert.AreEqual(0, fixture.DispelledCalls);
            Assert.AreEqual(1, fixture.RemovedCalls);
            Assert.AreEqual(8f, fixture.Move.MoveSpeed.Value, 0.001f);
        }

        [Test]
        public void Tick_PersistentCondition_DoesNotExpire()
        {
            using var fixture = new Fixture();
            SetField(fixture.Template, "persistsUntilRemoved", true);
            fixture.Bank.Apply(fixture.Template, fixture.Root, fixture.Root);

            fixture.Bank.Tick(100f);

            Assert.AreEqual(1, fixture.Bank.Conditions.Count);
            Assert.AreEqual(0, fixture.ExpiredCalls);
            Assert.AreEqual(0, fixture.DispelledCalls);
            Assert.AreEqual(0, fixture.RemovedCalls);
            Assert.AreEqual(10f, fixture.Move.MoveSpeed.Value, 0.001f);
        }

        [Test]
        public void ConditionFactor_AddsOwnerContributionFromRatio()
        {
            Assert.AreEqual(10f, ConditionFactor.Resolve(0f, 10f, 1f), 0.001f);
            Assert.AreEqual(55f, ConditionFactor.Resolve(5f, 10f, 5f), 0.001f);
            Assert.AreEqual(5f, ConditionFactor.Resolve(5f, 10f, 0f), 0.001f);
            Assert.AreEqual(5f, ConditionFactor.OwnerContribution(10f, 0.5f), 0.001f);
        }

        private sealed class Fixture : System.IDisposable
        {
            public GameObject Root { get; }
            public MoveModule Move { get; }
            public ConditionBank Bank { get; }
            public ConditionTemplate Template { get; }
            public int TickedCalls { get; private set; }
            public int ExpiredCalls { get; private set; }
            public int DispelledCalls { get; private set; }
            public int RemovedCalls { get; private set; }

            private readonly ModifyStatEffectTemplate modifyTemplate;
            private readonly RemoveStatModifiersEffectTemplate removeTemplate;
            private readonly CountingTickedEffectTemplate tickedCounter;
            private readonly CountingExpiredEffectTemplate expiredCounter;
            private readonly CountingDispelledEffectTemplate dispelledCounter;
            private readonly CountingRemovedEffectTemplate removedCounter;

            public Fixture()
            {
                this.Root = new GameObject(nameof(ConditionBankTests));
                this.Move = this.Root.AddComponent<MoveModule>();
                this.Move.MaxStableSpeed = 8f;
                if (this.Move.MoveSpeed is Stat stat)
                {
                    stat.Base = 8f;
                }

                this.Bank = this.Root.AddComponent<ConditionBank>();

                this.modifyTemplate = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
                SetField(this.modifyTemplate, "statTarget", EffectStatTarget.MoveSpeed);
                SetField(this.modifyTemplate, "mode", ModifierStackingMode.Additive);
                SetField(this.modifyTemplate, "value", 2f);

                this.removeTemplate = ScriptableObject.CreateInstance<RemoveStatModifiersEffectTemplate>();
                SetField(this.removeTemplate, "statTarget", EffectStatTarget.MoveSpeed);

                this.tickedCounter = ScriptableObject.CreateInstance<CountingTickedEffectTemplate>();
                this.tickedCounter.OnApply = () => this.TickedCalls++;

                this.expiredCounter = ScriptableObject.CreateInstance<CountingExpiredEffectTemplate>();
                this.expiredCounter.OnApply = () => this.ExpiredCalls++;

                this.dispelledCounter = ScriptableObject.CreateInstance<CountingDispelledEffectTemplate>();
                this.dispelledCounter.OnApply = () => this.DispelledCalls++;

                this.removedCounter = ScriptableObject.CreateInstance<CountingRemovedEffectTemplate>();
                this.removedCounter.OnApply = () => this.RemovedCalls++;

                this.Template = ScriptableObject.CreateInstance<ConditionTemplate>();
                this.Template.name = "Rampaging";
                SetField(this.Template, "duration", 3f);
                SetField(this.Template, "maxStacks", 5);
                SetField(this.Template, "stackRefreshMode", ConditionStackRefreshMode.RefreshAll);
                SetField(this.Template, "tickInterval", 1f);
                SetField(
                    this.Template,
                    "onAppliedEntries",
                    new[] { new EffectEntry(this.modifyTemplate, 0f) });
                SetField(
                    this.Template,
                    "onTickedEntries",
                    new[] { new EffectEntry(this.tickedCounter, 0f) });
                SetField(
                    this.Template,
                    "onExpiredEntries",
                    new[] { new EffectEntry(this.expiredCounter, 0f) });
                SetField(
                    this.Template,
                    "onDispelledEntries",
                    new[] { new EffectEntry(this.dispelledCounter, 0f) });
                SetField(
                    this.Template,
                    "onRemovedEntries",
                    new[]
                    {
                        new EffectEntry(this.removeTemplate, 0f),
                        new EffectEntry(this.removedCounter, 0f),
                    });
            }

            public void Dispose()
            {
                Object.DestroyImmediate(this.Template);
                Object.DestroyImmediate(this.modifyTemplate);
                Object.DestroyImmediate(this.removeTemplate);
                Object.DestroyImmediate(this.tickedCounter);
                Object.DestroyImmediate(this.expiredCounter);
                Object.DestroyImmediate(this.dispelledCounter);
                Object.DestroyImmediate(this.removedCounter);
                Object.DestroyImmediate(this.Root);
            }
        }

        private abstract class CountingEffectTemplate : EffectTemplate
        {
            public System.Action OnApply;

            public override IEffect Create(EffectPayload payload)
            {
                return new CallbackEffect(payload, this.OnApply);
            }
        }

        private sealed class CountingTickedEffectTemplate : CountingEffectTemplate
        {
        }

        private sealed class CountingExpiredEffectTemplate : CountingEffectTemplate
        {
        }

        private sealed class CountingDispelledEffectTemplate : CountingEffectTemplate
        {
        }

        private sealed class CountingRemovedEffectTemplate : CountingEffectTemplate
        {
        }

        private sealed class CallbackEffect : Effect
        {
            private readonly System.Action callback;

            public CallbackEffect(EffectPayload payload, System.Action callback)
                : base(payload)
            {
                this.callback = callback;
            }

            protected override void InvokeEffect()
            {
                this.callback?.Invoke();
            }
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }
    }
}
