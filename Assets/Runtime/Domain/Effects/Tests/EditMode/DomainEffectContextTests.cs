using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Effects
{
    public class DomainEffectContextTests
    {
        [Test]
        public void ModifyStatEffect_ConsumesContextSubjectAndSourceMarker()
        {
            var go = new GameObject(nameof(ModifyStatEffect_ConsumesContextSubjectAndSourceMarker));
            var move = go.AddComponent<MoveModule>();
            move.MaxStableSpeed = 8f;
            var moveSpeedField = typeof(MoveModule).GetField(
                "moveSpeedStat",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(moveSpeedField, Is.Not.Null);
            var moveSpeed = new Stat { Base = 8f };
            moveSpeedField.SetValue(move, moveSpeed);

            var bank = go.AddComponent<ConditionBank>();
            var condition = new FakeCondition();
            IEffectSource source = condition;
            var context = new EffectContext(bank, source, go);

            Assert.AreEqual(1f, context.Magnitude, 0.001f);

            new ModifyStatEffect(
                context,
                EffectStatTarget.MoveSpeed,
                ModifierStackingMode.Additive,
                2f,
                new PriorityModifierGroup(0)).Invoke();
            Assert.AreEqual(10f, move.MoveSpeed.Value, 0.001f);
            Assert.AreSame(condition, moveSpeed.Modifiers[0].Source);

            new RemoveStatModifiersEffect(context, EffectStatTarget.MoveSpeed).Invoke();
            Assert.AreEqual(8f, move.MoveSpeed.Value, 0.001f);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void Condition_CreatesEffectContextWithConditionSourceAndDefaultMagnitude()
        {
            var go = new GameObject(nameof(Condition_CreatesEffectContextWithConditionSourceAndDefaultMagnitude));
            var move = go.AddComponent<MoveModule>();
            move.MaxStableSpeed = 8f;
            if (move.MoveSpeed is Stat stat)
            {
                stat.Base = 8f;
            }

            var bank = go.AddComponent<ConditionBank>();
            var capture = ScriptableObject.CreateInstance<CaptureContextEffectTemplate>();
            var template = ScriptableObject.CreateInstance<ConditionTemplate>();
            SetField(template, "duration", 3f);
            SetField(template, "maxStacks", 1);
            SetField(template, "onAppliedEntries", new[] { new EffectEntry(capture, 0f) });

            bank.Apply(template, go, go);

            Assert.AreEqual(1, bank.Count(template));
            Assert.IsTrue(capture.HasCaptured);
            var context = capture.Captured;
            Assert.AreEqual(1f, context.Magnitude, 0.001f);
            Assert.AreEqual(0f, context.DeltaTime, 0.001f);
            Assert.IsInstanceOf<ICondition>(context.Source);
            Assert.AreSame(bank.Conditions[0], context.Source);
            Assert.AreSame(go, context.Originator);
            Assert.IsNotNull(context.Subject);

            Object.DestroyImmediate(capture);
            Object.DestroyImmediate(template);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void ContextPath_CreatesAndInvokesDomainEffects()
        {
            var go = new GameObject(nameof(ContextPath_CreatesAndInvokesDomainEffects));
            var move = go.AddComponent<MoveModule>();
            move.MaxStableSpeed = 8f;
            var moveSpeedField = typeof(MoveModule).GetField(
                "moveSpeedStat",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var moveSpeed = new Stat { Base = 8f };
            moveSpeedField.SetValue(move, moveSpeed);
            var bank = go.AddComponent<ConditionBank>();
            IEffectSource source = new FakeEffectSource();

            var template = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
            SetField(template, "statTarget", EffectStatTarget.MoveSpeed);
            SetField(template, "mode", ModifierStackingMode.Additive);
            SetField(template, "value", 2f);

            template.Create(EffectContexts.From(bank, source)).Invoke();
            Assert.AreEqual(10f, move.MoveSpeed.Value, 0.001f);
            Assert.AreSame(source, moveSpeed.Modifiers[0].Source);

            Object.DestroyImmediate(template);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Grants_ApplyContext_UsesDefaultMagnitudeAndSourceMarker()
        {
            var go = new GameObject(nameof(Grants_ApplyContext_UsesDefaultMagnitudeAndSourceMarker));
            var move = go.AddComponent<MoveModule>();
            move.MaxStableSpeed = 8f;
            var moveSpeedField = typeof(MoveModule).GetField(
                "moveSpeedStat",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var moveSpeed = new Stat { Base = 8f };
            moveSpeedField.SetValue(move, moveSpeed);
            var bank = go.AddComponent<ConditionBank>();
            var condition = new FakeCondition();
            var template = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
            SetField(template, "statTarget", EffectStatTarget.MoveSpeed);
            SetField(template, "mode", ModifierStackingMode.Additive);
            SetField(template, "value", 2f);

            var context = new EffectContext(
                bank,
                condition,
                go);
            new EffectsGrants().Apply(new EffectTemplate[] { template }, context);

            Assert.AreEqual(1f, context.Magnitude, 0.001f);
            Assert.AreEqual(10f, move.MoveSpeed.Value, 0.001f);
            Assert.AreSame(condition, moveSpeed.Modifiers[0].Source);

            Object.DestroyImmediate(template);
            Object.DestroyImmediate(go);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private sealed class CaptureContextEffectTemplate : EffectTemplate
        {
            public bool HasCaptured { get; private set; }

            public EffectContext Captured { get; private set; }

            public override IEffect Create(EffectContext context)
            {
                this.Captured = context;
                this.HasCaptured = true;
                return new NoOpEffect();
            }
        }

        private sealed class NoOpEffect : IEffect
        {
            public void Invoke()
            {
            }
        }

        private sealed class FakeEffectSource : IEffectSource
        {
        }

        private sealed class FakeCondition : ICondition
        {
            public IConditionTemplate Template => null;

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
    }
}
