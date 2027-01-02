using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.RunEconomy;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.RunsEconomy
{
    public class RunRewardScalarsTests
    {
        [Test]
        public void ModifyStat_AdjustsXpGoldAndShopScalars()
        {
            var go = new GameObject(nameof(ModifyStat_AdjustsXpGoldAndShopScalars));
            var scalars = go.AddComponent<RunRewardScalarsBehaviour>();
            ForceAwake(scalars);

            ApplyAdditive(scalars, EffectStatTarget.XpGainMultiplier, 0.25f);
            ApplyAdditive(scalars, EffectStatTarget.GoldGainMultiplier, 0.1f);
            ApplyAdditive(scalars, EffectStatTarget.ShopPriceMultiplier, -0.2f);

            Assert.That(scalars.XpGain.Value, Is.EqualTo(1.25f).Within(0.001f));
            Assert.That(scalars.GoldGain.Value, Is.EqualTo(1.1f).Within(0.001f));
            Assert.That(scalars.ShopPrice.Value, Is.EqualTo(0.8f).Within(0.001f));

            scalars.Reset();

            Assert.That(scalars.XpGain.Value, Is.EqualTo(1f).Within(0.001f));
            Assert.That(scalars.GoldGain.Value, Is.EqualTo(1f).Within(0.001f));
            Assert.That(scalars.ShopPrice.Value, Is.EqualTo(1f).Within(0.001f));

            Object.DestroyImmediate(go);
        }

        private static void ApplyAdditive(RunRewardScalarsBehaviour subject, EffectStatTarget target, float value)
        {
            var template = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
            SetField(template, "statTarget", target);
            SetField(template, "mode", ModifierStackingMode.Additive);
            SetField(template, "value", value);
            template.Create(EffectContexts.From(subject, subject)).Invoke();
            Object.DestroyImmediate(template);
        }

        private static void ForceAwake(RunRewardScalarsBehaviour behaviour)
        {
            var method = typeof(RunRewardScalarsBehaviour).GetMethod(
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