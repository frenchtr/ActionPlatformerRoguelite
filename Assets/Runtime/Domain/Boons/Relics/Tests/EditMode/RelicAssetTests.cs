using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons.Relics
{
    public class RelicAssetTests
    {
        private const string Folder = "Assets/Runtime/Content/Boons/Relics/";

        [Test]
        public void IronHeart_RaisesMaxHealthThenHeals()
        {
            var relic = Load("Fortitude.asset");
            AssertIdentity(relic, "iron-heart", false);
            AssertMaxHealthThenHeal(relic, 18f);
        }

        [Test]
        public void BloodOak_RaisesMaxHealthThenHeals()
        {
            var relic = Load("Colossus.asset");
            AssertIdentity(relic, "blood-oak", false);
            AssertMaxHealthThenHeal(relic, 25f);
        }

        [Test]
        public void KeenBlade_AddsWeaponDamage()
        {
            var relic = Load("Keen Edge.asset");
            AssertIdentity(relic, "keen-blade", false);
            AssertWeaponDamage(relic, 2f);
        }

        [Test]
        public void GlassFang_AddsWeaponDamage()
        {
            var relic = Load("Masterwork.asset");
            AssertIdentity(relic, "glass-fang", false);
            AssertWeaponDamage(relic, 4f);
        }

        [Test]
        public void LongBreath_ReducesCooldown_AndStaysLocked()
        {
            var relic = Load("Deep Focus.asset");
            AssertIdentity(relic, "long-breath", true);
            AssertCooldown(relic, 0.2f);
        }

        [Test]
        public void SwiftMind_ReducesCooldown()
        {
            var relic = Load("Haste.asset");
            AssertIdentity(relic, "swift-mind", false);
            AssertCooldown(relic, 0.15f);
        }

        [Test]
        public void Bloodrush_RegistersExistingCondition()
        {
            var relic = Load("Rampage.asset");
            AssertIdentity(relic, "bloodrush", false);
            Assert.That(relic.Effects.Count, Is.EqualTo(1));
            var register = relic.Effects[0] as RegisterConditionOnKillEffectTemplate;
            Assert.That(register, Is.Not.Null);
            Assert.That(register.ConditionTemplate, Is.Not.Null);
            Assert.That(register.ConditionTemplate.DisplayName, Is.EqualTo("Rampaging"));
            Assert.That(
                AssetDatabase.GetAssetPath(register.ConditionTemplate),
                Is.EqualTo("Assets/Runtime/Content/Conditions/Templates/Rampaging.asset"));
        }

        [Test]
        public void BloodPrice_ConvertsAbilityCost()
        {
            var relic = Load("Hemomancer.asset");
            AssertIdentity(relic, "blood-price", false);
            Assert.That(relic.DisplayName, Is.EqualTo("Hemomancer"));
            Assert.That(relic.Effects.Count, Is.EqualTo(2));
            Assert.That(relic.Effects[0], Is.InstanceOf<ConvertAbilityCostToHealthEffectTemplate>());
            var damage = relic.Effects[1] as ModifyStatEffectTemplate;
            Assert.That(damage, Is.Not.Null);
            Assert.That(damage.StatTarget, Is.EqualTo(EffectStatTarget.AbilityPower));
            Assert.That(damage.Mode, Is.EqualTo(ModifierStackingMode.PercentAdditive));
            Assert.That(damage.Value, Is.EqualTo(1f).Within(0.001f));
            Assert.That(relic.Rule, Is.EqualTo(BoonRuleId.BloodPact));
        }

        [Test]
        public void PhantomEdge_EnablesDashContact()
        {
            var relic = Load("Phantom Dash.asset");
            AssertIdentity(relic, "phantom-edge", false);
            Assert.That(relic.Effects.Count, Is.EqualTo(1));
            var trigger = relic.Effects[0] as RegisterFixedDamageTriggerEffectTemplate;
            Assert.That(trigger, Is.Not.Null);
            Assert.That(trigger.Trigger, Is.EqualTo(FixedDamageTrigger.DashContact));
            Assert.That(trigger.Magnitude, Is.EqualTo(25f).Within(0.001f));
            Assert.That(trigger.CardValue, Is.EqualTo(25f).Within(0.001f));
        }

        [Test]
        public void AbilityBoons_AreInTheRelicPool()
        {
            var provider = AssetDatabase.LoadAssetAtPath<RelicBoonProvider>(
                "Assets/Runtime/Content/Boons/Relics/Relic Offering Provider.asset");
            Assert.That(provider, Is.Not.Null);
            AssertPoolContains(provider, "Umbral Cut");
            AssertPoolContains(provider, "Nightblade");
            AssertPoolContains(provider, "First Cut");
            AssertPoolContains(provider, "Cull");
            AssertPoolContains(provider, "Marked for Death");
            AssertPoolContains(provider, "Killing Veil");
            AssertPoolContains(provider, "Quiet Blade");
            AssertPoolContains(provider, "Second Shade");
            AssertPoolContains(provider, "Hangman's Pull");
            AssertPoolContains(provider, "Iron Shackle");
            AssertPoolContains(provider, "No Escape");
            AssertPoolContains(provider, "Come Along");
            AssertPoolContains(provider, "Public Execution");
            AssertPoolContains(provider, "Line Breaker");
            AssertPoolContains(provider, "Close Quarters");
            AssertPoolContains(provider, "Killing Drop");
            AssertPoolContains(provider, "Crater");
            AssertPoolContains(provider, "Aftershock");
            AssertPoolContains(provider, "Scatter");
            AssertPoolContains(provider, "Hero's Return");
            AssertPoolContains(provider, "Ground Zero");
            AssertPoolContains(provider, "Drop Zone");
            AssertPoolContains(provider, "Waltz Opener");
            AssertPoolContains(provider, "Encore");
            AssertPoolContains(provider, "Crescendo");
            AssertPoolContains(provider, "Full Card");
            AssertPoolContains(provider, "Last Step");
            AssertPoolContains(provider, "Needlework");
            AssertPoolContains(provider, "Solo Turn");
            AssertPoolContains(provider, "Thunderhead");
            AssertPoolContains(provider, "Long Roll");
            AssertPoolContains(provider, "Forked Lightning");
            AssertPoolContains(provider, "Conductor");
            AssertPoolContains(provider, "Distant Thunder");
            AssertPoolContains(provider, "Cloudburst");
            AssertPoolContains(provider, "Afterclap");
        }

        [Test]
        public void ManaBarrier_EnablesAuthoredCondition()
        {
            var relic = Load("Aegis.asset");
            AssertIdentity(relic, "mana-barrier", false);
            Assert.That(relic.Effects.Count, Is.EqualTo(1));
            var barrier = relic.Effects[0] as EnableManaBarrierEffectTemplate;
            Assert.That(barrier, Is.Not.Null);
            Assert.That(barrier.ConditionTemplate, Is.Not.Null);
            Assert.That(barrier.ConditionTemplate.DisplayName, Is.EqualTo("Mana Barrier"));
            Assert.That(
                AssetDatabase.GetAssetPath(barrier.ConditionTemplate),
                Is.EqualTo("Assets/Runtime/Content/Conditions/Templates/Mana Barrier.asset"));
            Assert.That(barrier.ConditionTemplate.OnAppliedEntries.Length, Is.EqualTo(1));
            Assert.That(
                barrier.ConditionTemplate.OnAppliedEntries[0].Effect,
                Is.InstanceOf<DamageMitigatorEffectTemplate>());
        }

        private static void AssertPoolContains(RelicBoonProvider provider, string displayName)
        {
            for (var i = 0; i < provider.Relics.Count; i++)
            {
                if (provider.Relics[i] != null && provider.Relics[i].DisplayName == displayName)
                {
                    return;
                }
            }

            Assert.Fail(displayName + " is missing from the relic pool");
        }

        private static RelicDefinition Load(string fileName)
        {
            var path = Folder + fileName;
            var relic = AssetDatabase.LoadAssetAtPath<RelicDefinition>(path);
            Assert.That(relic, Is.Not.Null, path);
            return relic;
        }

        private static void AssertIdentity(RelicDefinition relic, string id, bool requiresMetaUnlock)
        {
            Assert.That(relic.Id, Is.EqualTo(id));
            Assert.That(relic.RequiresMetaUnlock, Is.EqualTo(requiresMetaUnlock));
        }

        private static void AssertMaxHealthThenHeal(RelicDefinition relic, float amount)
        {
            Assert.That(relic.Effects.Count, Is.EqualTo(2));
            var modify = relic.Effects[0] as ModifyStatEffectTemplate;
            var heal = relic.Effects[1] as HealEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(EffectStatTarget.MaximumHealth));
            Assert.That(modify.Mode, Is.EqualTo(ModifierStackingMode.Additive));
            Assert.That(modify.Value, Is.EqualTo(amount).Within(0.001f));
            Assert.That(heal, Is.Not.Null);
            Assert.That(heal.Amount, Is.EqualTo(amount).Within(0.001f));
        }

        private static void AssertWeaponDamage(RelicDefinition relic, float amount)
        {
            Assert.That(relic.Effects.Count, Is.EqualTo(1));
            var modify = relic.Effects[0] as ModifyStatEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(EffectStatTarget.AttackPower));
            Assert.That(modify.Mode, Is.EqualTo(ModifierStackingMode.Additive));
            Assert.That(modify.Value, Is.EqualTo(amount).Within(0.001f));
        }

        private static void AssertCooldown(RelicDefinition relic, float amount)
        {
            Assert.That(relic.Effects.Count, Is.EqualTo(1));
            var cooldown = relic.Effects[0] as ReduceAbilityCooldownEffectTemplate;
            Assert.That(cooldown, Is.Not.Null);
            Assert.That(cooldown.Amount, Is.EqualTo(amount).Within(0.001f));
        }
    }
}
