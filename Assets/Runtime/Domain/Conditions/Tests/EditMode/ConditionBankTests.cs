using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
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
            fixture.Bank.Apply(fixture.Template, fixture.Root);

            Assert.AreEqual(1, fixture.Bank.CountByTemplateId("kill-momentum"));
            Assert.AreEqual(10f, fixture.Move.MoveSpeed.Value, 0.001f);
        }

        [Test]
        public void Apply_RefreshAll_ResetsAllStackDurations()
        {
            using var fixture = new Fixture();
            fixture.Bank.Apply(fixture.Template, fixture.Root);
            fixture.Bank.Conditions[0].RemainingDuration = 0.5f;

            fixture.Bank.Apply(fixture.Template, fixture.Root);

            Assert.AreEqual(2, fixture.Bank.CountByTemplateId("kill-momentum"));
            Assert.AreEqual(3f, fixture.Bank.Conditions[0].RemainingDuration, 0.001f);
            Assert.AreEqual(3f, fixture.Bank.Conditions[1].RemainingDuration, 0.001f);
            Assert.AreEqual(12f, fixture.Move.MoveSpeed.Value, 0.001f);
        }

        [Test]
        public void Apply_AtMaxStacks_RefreshesWithoutExceedingCap()
        {
            using var fixture = new Fixture();
            for (var i = 0; i < 5; i++)
            {
                fixture.Bank.Apply(fixture.Template, fixture.Root);
            }

            fixture.Bank.Conditions[0].RemainingDuration = 0.25f;
            fixture.Bank.Apply(fixture.Template, fixture.Root);

            Assert.AreEqual(5, fixture.Bank.CountByTemplateId("kill-momentum"));
            Assert.AreEqual(3f, fixture.Bank.Conditions[0].RemainingDuration, 0.001f);
            Assert.AreEqual(18f, fixture.Move.MoveSpeed.Value, 0.001f);
        }

        [Test]
        public void Tick_ExpiresCondition_RunsExpiredThenRemoved_AndClearsSpeed()
        {
            using var fixture = new Fixture();
            fixture.Bank.Apply(fixture.Template, fixture.Root);
            Assert.AreEqual(10f, fixture.Move.MoveSpeed.Value, 0.001f);

            fixture.Bank.Tick(3.1f);

            Assert.AreEqual(0, fixture.Bank.Conditions.Count);
            Assert.AreEqual(8f, fixture.Move.MoveSpeed.Value, 0.001f);
            Assert.AreEqual(1, fixture.ExpiredCalls);
            Assert.AreEqual(0, fixture.DispelledCalls);
            Assert.AreEqual(1, fixture.RemovedCalls);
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

            fixture.Bank.Apply(fixture.Template, fixture.Root);

            Assert.AreEqual(1, count);
            Assert.AreSame(fixture.Bank, seen);
            Object.DestroyImmediate(bus);
        }

        [Test]
        public void Remove_Forced_RunsOnRemovedOnly()
        {
            using var fixture = new Fixture();
            fixture.Bank.Apply(fixture.Template, fixture.Root);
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
            fixture.Bank.Apply(fixture.Template, fixture.Root);
            var condition = fixture.Bank.Conditions[0];

            Assert.IsTrue(fixture.Bank.Dispel(condition));
            Assert.AreEqual(0, fixture.Bank.Conditions.Count);
            Assert.AreEqual(0, fixture.ExpiredCalls);
            Assert.AreEqual(1, fixture.DispelledCalls);
            Assert.AreEqual(1, fixture.RemovedCalls);
            Assert.AreEqual(8f, fixture.Move.MoveSpeed.Value, 0.001f);
        }

        [Test]
        public void Clear_RunsOnRemovedOnly()
        {
            using var fixture = new Fixture();
            fixture.Bank.Apply(fixture.Template, fixture.Root);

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
            fixture.Bank.Apply(fixture.Template, fixture.Root);

            fixture.Bank.Tick(100f);

            Assert.AreEqual(1, fixture.Bank.Conditions.Count);
            Assert.AreEqual(0, fixture.ExpiredCalls);
            Assert.AreEqual(0, fixture.DispelledCalls);
            Assert.AreEqual(0, fixture.RemovedCalls);
            Assert.AreEqual(10f, fixture.Move.MoveSpeed.Value, 0.001f);
        }

        private sealed class Fixture : System.IDisposable
        {
            public GameObject Root { get; }
            public MoveModule Move { get; }
            public ConditionBank Bank { get; }
            public ConditionTemplate Template { get; }
            public int ExpiredCalls { get; private set; }
            public int DispelledCalls { get; private set; }
            public int RemovedCalls { get; private set; }

            private readonly ModifyStatEffectTemplate modifyTemplate;
            private readonly RemoveStatModifiersEffectTemplate removeTemplate;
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

                this.expiredCounter = ScriptableObject.CreateInstance<CountingExpiredEffectTemplate>();
                this.expiredCounter.OnApply = () => this.ExpiredCalls++;

                this.dispelledCounter = ScriptableObject.CreateInstance<CountingDispelledEffectTemplate>();
                this.dispelledCounter.OnApply = () => this.DispelledCalls++;

                this.removedCounter = ScriptableObject.CreateInstance<CountingRemovedEffectTemplate>();
                this.removedCounter.OnApply = () => this.RemovedCalls++;

                this.Template = ScriptableObject.CreateInstance<ConditionTemplate>();
                SetField(this.Template, "id", "kill-momentum");
                SetField(this.Template, "duration", 3f);
                SetField(this.Template, "maxStacks", 5);
                SetField(this.Template, "stackRefreshMode", ConditionStackRefreshMode.RefreshAll);
                SetField(this.Template, "onAppliedEffects", new EffectTemplate[] { this.modifyTemplate });
                SetField(this.Template, "onExpiredEffects", new EffectTemplate[] { this.expiredCounter });
                SetField(this.Template, "onDispelledEffects", new EffectTemplate[] { this.dispelledCounter });
                SetField(
                    this.Template,
                    "onRemovedEffects",
                    new EffectTemplate[] { this.removeTemplate, this.removedCounter });
            }

            public void Dispose()
            {
                Object.DestroyImmediate(this.Template);
                Object.DestroyImmediate(this.modifyTemplate);
                Object.DestroyImmediate(this.removeTemplate);
                Object.DestroyImmediate(this.expiredCounter);
                Object.DestroyImmediate(this.dispelledCounter);
                Object.DestroyImmediate(this.removedCounter);
                Object.DestroyImmediate(this.Root);
            }
        }

        private abstract class CountingEffectTemplate : EffectTemplate
        {
            public System.Action OnApply;

            public override IEffect Create(EffectSituation situation)
            {
                return new CallbackEffect(situation, this.OnApply);
            }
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

            public CallbackEffect(EffectSituation situation, System.Action callback)
                : base(situation)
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
