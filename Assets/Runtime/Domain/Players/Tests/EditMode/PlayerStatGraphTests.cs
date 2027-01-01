using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Players
{
    public class PlayerStatGraphTests
    {
        [Test]
        public void StatTargets_UseAttackPowerAndAbilityPower_AndKeepAbilityRadius()
        {
            Assert.That(EffectStatTarget.AttackPower, Is.EqualTo((EffectStatTarget)2));
            Assert.That(EffectStatTarget.AbilityPower, Is.EqualTo((EffectStatTarget)4));
            Assert.That(EffectStatTarget.AbilityRadius, Is.EqualTo((EffectStatTarget)5));
            Assert.That(System.Enum.GetNames(typeof(EffectStatTarget)), Does.Contain("AttackPower"));
            Assert.That(System.Enum.GetNames(typeof(EffectStatTarget)), Does.Contain("AbilityPower"));
            Assert.That(System.Enum.GetNames(typeof(EffectStatTarget)), Does.Not.Contain("WeaponDamage"));
            Assert.That(System.Enum.GetNames(typeof(EffectStatTarget)), Does.Not.Contain("AbilityDamage"));
        }

        [Test]
        public void MightFive_WithDefaultWeights_AddsFiveAttackPowerAndTwoPointFiveAbilityPower()
        {
            var graph = new PlayerStatGraph();
            graph.SetAttackPowerBase(30f);
            graph.SetAbilityPowerBase(55f);
            graph.MightStat.Base = 5f;

            Assert.That(graph.AttackWeight, Is.EqualTo(1f).Within(0.001f));
            Assert.That(graph.AbilityWeight, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(graph.AttackPower.Value, Is.EqualTo(35f).Within(0.001f));
            Assert.That(graph.AbilityPower.Value, Is.EqualTo(57.5f).Within(0.001f));
        }

        [Test]
        public void MightContribution_IsScaledByLaterAttackPowerModifiers()
        {
            var graph = new PlayerStatGraph();
            graph.SetAttackPowerBase(10f);
            graph.MightStat.Base = 5f;
            graph.AttackPowerStat.AddModifier(new StatModifier(
                new PriorityModifierGroup(0),
                ModifierStackingMode.PercentAdditive,
                1f));

            Assert.That(graph.AttackPower.Value, Is.EqualTo(30f).Within(0.001f));
        }

        [Test]
        public void WeaponSwap_ChangesAttackPowerBase_CharacterBaseSuppliesAbilityPower()
        {
            var player = new GameObject(nameof(WeaponSwap_ChangesAttackPowerBase_CharacterBaseSuppliesAbilityPower));
            player.SetActive(false);
            var graph = player.AddComponent<PlayerStatGraphBehaviour>();
            graph.ApplyCharacterBases(55f, 2.2f);
            var weapon = player.AddComponent<WeaponModule>();
            var caster = player.AddComponent<AbilityCasterModule>();
            player.SetActive(true);
            caster.Initialize();

            var first = BuildWeapon("First", 14f);
            var second = BuildWeapon("Second", 22f);
            weapon.Equip(first);
            Assert.That(graph.AttackPower.Base, Is.EqualTo(14f).Within(0.001f));
            Assert.That(graph.AbilityPower.Base, Is.EqualTo(55f).Within(0.001f));
            Assert.That(caster.Damage.Value, Is.EqualTo(55f).Within(0.001f));

            weapon.Equip(second);
            Assert.That(graph.AttackPower.Base, Is.EqualTo(22f).Within(0.001f));
            Assert.That(weapon.Damage.Base, Is.EqualTo(22f).Within(0.001f));
            Assert.That(graph.AbilityPower.Base, Is.EqualTo(55f).Within(0.001f));

            Object.DestroyImmediate(player);
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
        }

        [Test]
        public void MightChange_RecomputesInputsThenDerived_AndFiresOneGraphEvent()
        {
            var graph = new PlayerStatGraph();
            graph.SetAttackPowerBase(10f);
            graph.SetAbilityPowerBase(20f);
            var events = 0;
            var attackWhenFired = 0f;
            var abilityWhenFired = 0f;
            graph.Changed += () =>
            {
                events++;
                attackWhenFired = graph.AttackPower.Value;
                abilityWhenFired = graph.AbilityPower.Value;
            };

            graph.MightStat.Base = 5f;

            Assert.That(events, Is.EqualTo(1));
            Assert.That(attackWhenFired, Is.EqualTo(15f).Within(0.001f));
            Assert.That(abilityWhenFired, Is.EqualTo(22.5f).Within(0.001f));
        }

        [Test]
        public void DerivedPass_DoesNotWriteModifiersIntoInputStats()
        {
            var graph = new PlayerStatGraph();
            graph.SetAttackPowerBase(10f);
            graph.SetAbilityPowerBase(20f);
            graph.MightStat.Base = 5f;

            Assert.That(graph.Might.Modifiers.Count, Is.EqualTo(0));
            Assert.That(graph.AttackPower.Modifiers.Count, Is.EqualTo(0));
            Assert.That(graph.AbilityPower.Modifiers.Count, Is.EqualTo(0));
            Assert.That(graph.AttackPowerStat.DerivedFlat, Is.EqualTo(5f).Within(0.001f));
            Assert.That(graph.AbilityPowerStat.DerivedFlat, Is.EqualTo(2.5f).Within(0.001f));
        }

        [Test]
        public void HonedBladeEvokerAndShockwave_ModifyTheRenamedPlayerStats()
        {
            var player = new GameObject(nameof(HonedBladeEvokerAndShockwave_ModifyTheRenamedPlayerStats));
            player.SetActive(false);
            var graph = player.AddComponent<PlayerStatGraphBehaviour>();
            graph.ApplyCharacterBases(55f, 2.2f);
            player.AddComponent<WeaponModule>();
            var caster = player.AddComponent<AbilityCasterModule>();
            var host = player.AddComponent<RunHostBehaviour>();
            player.SetActive(true);
            caster.Initialize();
            InvokeAwake(host);

            var honed = Load<WeaponDamageBoon>("Honed Blade.asset");
            var evoker = Load<AbilityCooldownBoon>("Evoker.asset");
            var shockwave = Load<AbilityCooldownBoon>("Shockwave.asset");
            Assert.That(((ModifyStatEffectTemplate)honed.Effects[0]).StatTarget, Is.EqualTo(EffectStatTarget.AttackPower));
            Assert.That(((ModifyStatEffectTemplate)evoker.Effects[0]).StatTarget, Is.EqualTo(EffectStatTarget.AbilityPower));
            Assert.That(((ModifyStatEffectTemplate)shockwave.Effects[0]).StatTarget, Is.EqualTo(EffectStatTarget.AbilityRadius));

            honed.Apply(host);
            evoker.Apply(host);
            shockwave.Apply(host);

            Assert.That(graph.AttackPower.Value, Is.EqualTo(graph.AttackPower.Base + 3f).Within(0.001f));
            Assert.That(graph.AbilityPower.Value, Is.EqualTo(61f).Within(0.001f));
            Assert.That(graph.AbilityRadius.Value, Is.EqualTo(2.4f).Within(0.001f));
            Assert.That(caster.Damage.Value, Is.EqualTo(61f).Within(0.001f));
            Assert.That(caster.Radius.Value, Is.EqualTo(2.4f).Within(0.001f));

            Object.DestroyImmediate(player);
        }

        [Test]
        public void WeaponAndAbilityModules_ExposeReadOnlyViews()
        {
            var player = new GameObject(nameof(WeaponAndAbilityModules_ExposeReadOnlyViews));
            player.SetActive(false);
            player.AddComponent<PlayerStatGraphBehaviour>();
            var weapon = player.AddComponent<WeaponModule>();
            var caster = player.AddComponent<AbilityCasterModule>();
            player.SetActive(true);
            caster.Initialize();

            Assert.That(weapon.Damage, Is.InstanceOf<StatView>());
            Assert.That(caster.Damage, Is.InstanceOf<StatView>());
            Assert.That(caster.Radius, Is.InstanceOf<StatView>());
            Assert.Throws<System.InvalidOperationException>(() => weapon.Damage.AddModifier(
                new StatModifier(new PriorityModifierGroup(0), ModifierStackingMode.Additive, 1f)));

            Object.DestroyImmediate(player);
        }

        private static T Load<T>(string fileName) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>("Assets/Runtime/Content/Offerings/" + fileName);
            Assert.That(asset, Is.Not.Null, fileName);
            return asset;
        }

        private static GameObject BuildWeapon(string name, float damage)
        {
            var root = new GameObject(name);
            WeaponCast.Populate(root);
            var swing = root.GetComponentInChildren<SwingDamageEffect>(true);
            swing.Damage = damage;
            return root;
        }

        private static void InvokeAwake(object target)
        {
            var method = target.GetType().GetMethod(
                "Awake",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            method?.Invoke(target, null);
        }
    }
}
