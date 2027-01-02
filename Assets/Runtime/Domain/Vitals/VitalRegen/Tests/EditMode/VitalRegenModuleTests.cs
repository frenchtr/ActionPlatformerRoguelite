using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.VitalRegen;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.VitalRegen
{
    public class VitalRegenModuleTests
    {
        [Test]
        public void AddHealthRegenEffect_IncreasesHealthPerSecond()
        {
            var go = new GameObject(nameof(AddHealthRegenEffect_IncreasesHealthPerSecond));
            var module = go.AddComponent<VitalRegenModule>();
            ForceAwake(module);

            Assert.That(module.HealthPerSecond, Is.EqualTo(0f).Within(0.001f));

            var template = ScriptableObject.CreateInstance<AddHealthRegenEffectTemplate>();
            SetField(template, "healthPerSecond", 2.5f);
            template.Create(EffectContexts.From(module, module)).Invoke();

            Assert.That(module.HealthPerSecond, Is.EqualTo(2.5f).Within(0.001f));

            module.ResetTuning();
            Assert.That(module.HealthPerSecond, Is.EqualTo(0f).Within(0.001f));

            Object.DestroyImmediate(template);
            Object.DestroyImmediate(go);
        }

        private static void ForceAwake(VitalRegenModule module)
        {
            var method = typeof(VitalRegenModule).GetMethod(
                "Awake",
                BindingFlags.Instance | BindingFlags.NonPublic);
            method?.Invoke(module, null);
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