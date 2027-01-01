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
    public class DomainEffectPayloadTests
    {
        [Test]
        public void ModifyStatEffect_ConsumesPayloadSubjectAndSourceMarker()
        {
            var go = new GameObject(nameof(ModifyStatEffect_ConsumesPayloadSubjectAndSourceMarker));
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
            var source = EffectSource.FromCondition(condition);
            var payload = new EffectPayload(bank, source, go);

            Assert.AreEqual(1f, payload.Magnitude, 0.001f);

            new ModifyStatEffect(
                payload,
                EffectStatTarget.MoveSpeed,
                ModifierStackingMode.Additive,
                2f,
                new PriorityModifierGroup(0)).Invoke();
            Assert.AreEqual(10f, move.MoveSpeed.Value, 0.001f);
            Assert.AreSame(condition, moveSpeed.Modifiers[0].Source);

            new RemoveStatModifiersEffect(payload, EffectStatTarget.MoveSpeed).Invoke();
            Assert.AreEqual(8f, move.MoveSpeed.Value, 0.001f);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void Condition_CreatesEffectPayloadWithConditionSourceAndDefaultMagnitude()
        {
            var go = new GameObject(nameof(Condition_CreatesEffectPayloadWithConditionSourceAndDefaultMagnitude));
            var move = go.AddComponent<MoveModule>();
            move.MaxStableSpeed = 8f;
            if (move.MoveSpeed is Stat stat)
            {
                stat.Base = 8f;
            }

            var bank = go.AddComponent<ConditionBank>();
            var capture = ScriptableObject.CreateInstance<CapturePayloadEffectTemplate>();
            var template = ScriptableObject.CreateInstance<ConditionTemplate>();
            SetField(template, "id", "payload-condition");
            SetField(template, "duration", 3f);
            SetField(template, "maxStacks", 1);
            SetField(template, "onAppliedEffects", new EffectTemplate[] { capture });

            bank.Apply(template, go);

            Assert.AreEqual(1, bank.CountByTemplateId("payload-condition"));
            Assert.IsTrue(capture.HasCaptured);
            var payload = capture.Captured;
            Assert.AreEqual(1f, payload.Magnitude, 0.001f);
            Assert.AreEqual(0f, payload.DeltaTime, 0.001f);
            Assert.AreEqual(EffectSourceKind.Condition, payload.Source.Kind);
            Assert.AreSame(bank.Conditions[0], payload.Source.Value);
            Assert.AreSame(go, payload.Originator);
            Assert.IsNotNull(payload.Subject);

            Object.DestroyImmediate(capture);
            Object.DestroyImmediate(template);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void OldSituationPath_StillCreatesAndInvokesDomainEffects()
        {
            var go = new GameObject(nameof(OldSituationPath_StillCreatesAndInvokesDomainEffects));
            var move = go.AddComponent<MoveModule>();
            move.MaxStableSpeed = 8f;
            var moveSpeedField = typeof(MoveModule).GetField(
                "moveSpeedStat",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var moveSpeed = new Stat { Base = 8f };
            moveSpeedField.SetValue(move, moveSpeed);
            var bank = go.AddComponent<ConditionBank>();
            var source = new object();

            var template = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
            SetField(template, "statTarget", EffectStatTarget.MoveSpeed);
            SetField(template, "mode", ModifierStackingMode.Additive);
            SetField(template, "value", 2f);

            template.Create(new EffectSituation(bank, source)).Invoke();
            Assert.AreEqual(10f, move.MoveSpeed.Value, 0.001f);
            Assert.AreSame(source, moveSpeed.Modifiers[0].Source);

            Object.DestroyImmediate(template);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Grants_ApplyPayload_UsesDefaultMagnitudeAndSourceMarker()
        {
            var go = new GameObject(nameof(Grants_ApplyPayload_UsesDefaultMagnitudeAndSourceMarker));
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

            var payload = new EffectPayload(
                bank,
                EffectSource.FromCondition(condition),
                go);
            new EffectsGrants().Apply(new EffectTemplate[] { template }, payload);

            Assert.AreEqual(1f, payload.Magnitude, 0.001f);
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

        private sealed class CapturePayloadEffectTemplate : EffectTemplate
        {
            public bool HasCaptured { get; private set; }

            public EffectPayload Captured { get; private set; }

            public override IEffect Create(EffectSituation situation)
            {
                return this.Create(EffectPayloadAdapter.FromSituation(situation));
            }

            public override IEffect Create(EffectPayload payload)
            {
                this.Captured = payload;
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

        private sealed class FakeCondition : ICondition
        {
            public string TemplateId => "fake";

            public IConditionTemplate Template => null;

            public float RemainingDuration { get; set; }

            public void OnApplied(EffectContext context)
            {
            }

            public void OnTicked(EffectContext context)
            {
            }

            public void OnExpired(EffectContext context)
            {
            }

            public void OnDispelled(EffectContext context)
            {
            }

            public void OnRemoved(EffectContext context)
            {
            }
        }
    }
}
