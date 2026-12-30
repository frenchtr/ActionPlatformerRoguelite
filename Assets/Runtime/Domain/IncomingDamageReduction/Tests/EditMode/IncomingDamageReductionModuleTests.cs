using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Domain.IncomingDamageReduction;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.IncomingDamageReduction
{
    public class IncomingDamageReductionModuleTests
    {
        [Test]
        public void Mitigator_AppliesReductionFraction()
        {
            var go = new GameObject(nameof(Mitigator_AppliesReductionFraction));
            var healthBehaviour = go.AddComponent<HealthBehaviour>();
            ForceHealthAwake(healthBehaviour);

            var module = go.AddComponent<IncomingDamageReductionModule>();
            ForceAwake(module);
            module.enabled = false;
            module.enabled = true;
            module.AddReduction(0.25f);
            module.BeforeUpdate(new CharacterSimulationContext { DeltaTime = 0.016f });

            healthBehaviour.Health.TakeDamage(null, 40f, null);
            Assert.That(healthBehaviour.Health.Current.Value, Is.EqualTo(70f).Within(0.001f));

            module.ResetTuning();
            healthBehaviour.Health.TakeDamage(null, 40f, null);
            Assert.That(healthBehaviour.Health.Current.Value, Is.EqualTo(30f).Within(0.001f));

            Object.DestroyImmediate(go);
        }

        [Test]
        public void AddIncomingDamageReductionEffect_AddsToModule()
        {
            var go = new GameObject(nameof(AddIncomingDamageReductionEffect_AddsToModule));
            var module = go.AddComponent<IncomingDamageReductionModule>();
            var template = ScriptableObject.CreateInstance<AddIncomingDamageReductionEffectTemplate>();
            SetField(template, "reductionFraction", 0.1f);
            template.Create(new EffectSituation(module, module)).Invoke();

            Assert.That(module.ReductionFraction, Is.EqualTo(0.1f).Within(0.001f));

            Object.DestroyImmediate(template);
            Object.DestroyImmediate(go);
        }

        private static void ForceAwake(IncomingDamageReductionModule module)
        {
            var method = typeof(IncomingDamageReductionModule).GetMethod(
                "Awake",
                BindingFlags.Instance | BindingFlags.NonPublic);
            method?.Invoke(module, null);
        }

        private static void ForceHealthAwake(HealthBehaviour behaviour)
        {
            var method = typeof(HealthBehaviour).GetMethod(
                "Awake",
                BindingFlags.Instance | BindingFlags.NonPublic);
            method?.Invoke(behaviour, null);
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