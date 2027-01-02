using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class AbilityScalingTests
    {
        [Test]
        public void ResolveDamage_AppliesAttackPowerAbilityPowerAndFlat()
        {
            var damage = AbilityScalingMath.ResolveDamage(
                attackPower: 35f,
                abilityPower: 55f,
                attackPowerRatio: 0.2f,
                abilityPowerRatio: 0.2f,
                flat: 1.5f);

            Assert.That(damage, Is.EqualTo(19.5f).Within(0.001f));
        }

        [Test]
        public void ResolveDamage_KeepsDecimals()
        {
            var damage = AbilityScalingMath.ResolveDamage(35f, 55f, 0.25f, 0.1f, 0f);
            Assert.That(damage, Is.EqualTo(14.25f).Within(0.001f));
        }

        [Test]
        public void ResolveRadius_AddsAbilityRadiusDelta_AndIgnoresAbilityPowerWhenRatioIsZero()
        {
            var radius = AbilityScalingMath.ResolveRadius(
                authoredRadius: 2.8f,
                abilityRadius: 2.4f,
                abilityRadiusBase: 2.2f,
                abilityRadiusRatio: 1f,
                abilityPower: 80f,
                abilityPowerRadiusRatio: 0f);

            Assert.That(radius, Is.EqualTo(3f).Within(0.001f));
        }

        [Test]
        public void ResolveRadius_KeepsDecimals()
        {
            var radius = AbilityScalingMath.ResolveRadius(2.2f, 2.35f, 2.2f, 1f, 55f, 0f);
            Assert.That(radius, Is.EqualTo(2.35f).Within(0.001f));
        }

        [Test]
        public void ResolveCount_Floors_AndKeepsTheBaseCountAsMinimum()
        {
            Assert.That(AbilityScalingMath.ResolveCount(10, 55f, 0.02f, 0f), Is.EqualTo(11));
            Assert.That(AbilityScalingMath.ResolveCount(10, 40f, 0.02f, 0f), Is.EqualTo(10));
            Assert.That(AbilityScalingMath.ResolveCount(10, 0f, 0.02f, 0f), Is.EqualTo(10));
            Assert.That(AbilityScalingMath.ResolveCount(10, 55f, 0f, 0f), Is.EqualTo(10));
        }

        [Test]
        public void DamageEffect_ReadsLiveStatsWhenTheAbilityActs()
        {
            var owner = new GameObject(nameof(DamageEffect_ReadsLiveStatsWhenTheAbilityActs));
            try
            {
                var graph = owner.AddComponent<PlayerStatGraphBehaviour>();
                graph.ApplyCharacterBases(55f, 2.2f);
                graph.SetAttackPowerBase(35f);
                var caster = owner.AddComponent<AbilityCasterModule>();
                caster.Initialize();

                var abilityGo = new GameObject("ScaledPulse");
                abilityGo.transform.SetParent(owner.transform, false);
                var scaling = abilityGo.AddComponent<AbilityScaling>();
                scaling.AttackPowerRatio = 0f;
                scaling.AbilityPowerRatio = 1f;
                scaling.Flat = 0f;
                var effect = abilityGo.AddComponent<DamageEffect>();
                effect.Damage = 1f;

                var targetObject = new GameObject("AbilityScalingTarget");
                targetObject.SetActive(false);
                var health = targetObject.AddComponent<HealthBehaviour>();
                InvokeAwake(health);
                targetObject.SetActive(true);
                health.Health.Reset();

                var context = new AbilityContext
                {
                    Owner = owner,
                    Caster = caster,
                };
                context.Targets.Add(health);

                effect.Apply(context);
                Assert.That(health.Health.Current.Value, Is.EqualTo(health.Health.Maximum.Value - 55f).Within(0.001f));

                graph.Graph.AbilityPowerStat.AddModifier(new StatModifier(
                    new PriorityModifierGroup(0),
                    ModifierStackingMode.Additive,
                    10f));
                health.Health.Reset();
                context.Targets.Clear();
                context.Targets.Add(health);
                effect.Apply(context);
                Assert.That(health.Health.Current.Value, Is.EqualTo(health.Health.Maximum.Value - 65f).Within(0.001f));

                Object.DestroyImmediate(targetObject);
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void SelfAim_DerivesRadiusFromAuthoredSizeAndAbilityRadius()
        {
            var owner = new GameObject(nameof(SelfAim_DerivesRadiusFromAuthoredSizeAndAbilityRadius));
            try
            {
                var graph = owner.AddComponent<PlayerStatGraphBehaviour>();
                graph.ApplyCharacterBases(55f, 2.2f);
                var abilityGo = new GameObject("ScaledAim");
                abilityGo.transform.SetParent(owner.transform, false);
                var scaling = abilityGo.AddComponent<AbilityScaling>();
                scaling.AbilityRadiusRatio = 1f;
                scaling.AbilityPowerRadiusRatio = 0f;
                var aim = abilityGo.AddComponent<SelfAim>();
                aim.Radius = 2.2f;
                aim.HeightOffset = 1f;

                graph.Graph.AbilityRadiusStat.AddModifier(new StatModifier(
                    new PriorityModifierGroup(0),
                    ModifierStackingMode.Additive,
                    0.2f));
                graph.Graph.AbilityPowerStat.AddModifier(new StatModifier(
                    new PriorityModifierGroup(0),
                    ModifierStackingMode.Additive,
                    20f));

                var context = new AbilityContext { Owner = owner };
                aim.Commit(context);

                Assert.That(context.AimData.Radius, Is.EqualTo(2.4f).Within(0.001f));
                Assert.That(aim.HeightOffset, Is.EqualTo(1f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void CatalogAbilities_AuthorLiveScalingRatios()
        {
            AssertCatalogScaling("Assets/Runtime/Content/Abilities/SignaturePulse.prefab", 0f, 1f, 1f, 0f);
            AssertCatalogScaling("Assets/Runtime/Content/Abilities/Arc.prefab", 0f, 1f, 1f, 0f);
            AssertCatalogScaling("Assets/Runtime/Content/Abilities/Skyfall.prefab", 0f, 1f, 1f, 0f);
            AssertCatalogScaling("Assets/Runtime/Content/Abilities/RollingThunder.prefab", 0f, 1f, 0f, 0f);
            AssertCatalogScaling("Assets/Runtime/Content/Abilities/FlickeringWaltz.prefab", 0.2f, 0.2f, 0f, 0.02f);
            AssertCatalogScaling("Assets/Runtime/Content/Abilities/Grapple.prefab", 2f, 0.25f, 0f, 0f);
            AssertCatalogScaling("Assets/Runtime/Content/Abilities/Shadowstep.prefab", 1.5f, 0.25f, 0f, 0f);
        }

        private static void AssertCatalogScaling(
            string path,
            float attackPowerRatio,
            float abilityPowerRatio,
            float abilityRadiusRatio,
            float abilityPowerCountRatio)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path);
            var scaling = prefab.GetComponent<AbilityScaling>();
            Assert.That(scaling, Is.Not.Null, path);
            Assert.That(scaling.AttackPowerRatio, Is.EqualTo(attackPowerRatio).Within(0.001f), path);
            Assert.That(scaling.AbilityPowerRatio, Is.EqualTo(abilityPowerRatio).Within(0.001f), path);
            Assert.That(scaling.AbilityRadiusRatio, Is.EqualTo(abilityRadiusRatio).Within(0.001f), path);
            Assert.That(scaling.AbilityPowerRadiusRatio, Is.EqualTo(0f).Within(0.001f), path);
            Assert.That(scaling.AbilityPowerCountRatio, Is.EqualTo(abilityPowerCountRatio).Within(0.001f), path);
        }

        private static void InvokeAwake(HealthBehaviour health)
        {
            typeof(HealthBehaviour)
                .GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.Invoke(health, null);
        }
    }
}
