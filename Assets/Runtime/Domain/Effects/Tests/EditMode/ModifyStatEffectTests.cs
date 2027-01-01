using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Effects
{
    public class ModifyStatEffectTests
    {
        [Test]
        public void ModifyStat_AddsModifier_AndRemoveClearsByConditionSource()
        {
            var go = new GameObject(nameof(ModifyStat_AddsModifier_AndRemoveClearsByConditionSource));
            var move = go.AddComponent<MoveModule>();
            move.MaxStableSpeed = 8f;
            // EditMode AddComponent does not always run Awake before the assertion.
            var moveSpeedField = typeof(MoveModule).GetField(
                "moveSpeedStat",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(moveSpeedField, Is.Not.Null);
            var moveSpeed = new Stat { Base = 8f };
            moveSpeedField.SetValue(move, moveSpeed);

            var bank = go.AddComponent<ConditionBank>();
            var condition = new FakeCondition();

            var modifyTemplate = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
            SetField(modifyTemplate, "statTarget", EffectStatTarget.MoveSpeed);
            SetField(modifyTemplate, "mode", ModifierStackingMode.Additive);
            SetField(modifyTemplate, "value", 2f);

            var payload = new EffectPayload(
                bank,
                EffectSource.FromCondition(condition),
                go);
            var first = modifyTemplate.Create(payload);
            var second = modifyTemplate.Create(payload);
            Assert.AreNotSame(first, second);
            first.Invoke();
            Assert.AreEqual(10f, move.MoveSpeed.Value, 0.001f);

            var removeTemplate = ScriptableObject.CreateInstance<RemoveStatModifiersEffectTemplate>();
            SetField(removeTemplate, "statTarget", EffectStatTarget.MoveSpeed);
            removeTemplate.Create(payload).Invoke();
            Assert.AreEqual(8f, move.MoveSpeed.Value, 0.001f);

            Object.DestroyImmediate(modifyTemplate);
            Object.DestroyImmediate(removeTemplate);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void ApplyConditionEffect_AppliesTemplateToBank()
        {
            var go = new GameObject(nameof(ApplyConditionEffect_AppliesTemplateToBank));
            var bank = go.AddComponent<ConditionBank>();
            var conditionTemplate = ScriptableObject.CreateInstance<ConditionTemplate>();
            SetField(conditionTemplate, "id", "test-condition");
            SetField(conditionTemplate, "duration", 3f);
            SetField(conditionTemplate, "maxStacks", 5);
            SetField(conditionTemplate, "stackRefreshMode", ConditionStackRefreshMode.RefreshAll);

            var applyTemplate = ScriptableObject.CreateInstance<ApplyConditionEffectTemplate>();
            SetField(applyTemplate, "conditionTemplate", conditionTemplate);

            applyTemplate.Create(new EffectPayload(bank, EffectSource.None, go)).Invoke();

            Assert.AreEqual(1, bank.CountByTemplateId("test-condition"));

            Object.DestroyImmediate(applyTemplate);
            Object.DestroyImmediate(conditionTemplate);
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

        private sealed class FakeCondition : ICondition
        {
            public string TemplateId => "fake";

            public IConditionTemplate Template => null;

            public float RemainingDuration { get; set; } = 3f;

            public void OnApplied(ConditionPayload payload)
            {
            }

            public void OnTicked(ConditionPayload payload)
            {
            }

            public void OnExpired(ConditionPayload payload)
            {
            }

            public void OnDispelled(ConditionPayload payload)
            {
            }

            public void OnRemoved(ConditionPayload payload)
            {
            }
        }
    }
}
