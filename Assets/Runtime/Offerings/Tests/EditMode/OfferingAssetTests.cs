using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class OfferingAssetTests
    {
        private const string Folder = "Assets/Runtime/Offerings/";

        [Test]
        public void VitalSurge_Heals()
        {
            AssertHeal("Vital Surge.asset", 25f);
        }

        [Test]
        public void Mending_Heals()
        {
            AssertHeal("Mending.asset", 15f);
        }

        [Test]
        public void SecondWind_Heals()
        {
            AssertHeal("Second Wind.asset", 50f);
        }

        [Test]
        public void Fortify_RaisesMaxHealthThenHeals()
        {
            AssertMaxHealthThenHeal("Fortify.asset", 40f);
        }

        [Test]
        public void IronSkin_RaisesMaxHealthThenHeals()
        {
            AssertMaxHealthThenHeal("Iron Skin.asset", 20f);
        }

        [Test]
        public void SharpenedEdge_AddsWeaponDamage()
        {
            var offering = Load<WeaponDamageUpgradeOffering>("Sharpened Edge.asset");
            Assert.That(offering.Effects.Count, Is.EqualTo(1));
            var modify = offering.Effects[0] as ModifyStatEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(EffectStatTarget.WeaponDamage));
            Assert.That(modify.Mode, Is.EqualTo(ModifierStackingMode.Additive));
            Assert.That(modify.Value, Is.EqualTo(10f).Within(0.001f));
        }

        [Test]
        public void QuickenedFocus_ReducesCooldown()
        {
            var offering = Load<AbilityCooldownUpgradeOffering>("Quickened Focus.asset");
            Assert.That(offering.Effects.Count, Is.EqualTo(1));
            var cooldown = offering.Effects[0] as ReduceAbilityCooldownEffectTemplate;
            Assert.That(cooldown, Is.Not.Null);
            Assert.That(cooldown.Amount, Is.EqualTo(0.5f).Within(0.001f));
        }

        [Test]
        public void IronReserve_RaisesMaxHealthWithoutHeal()
        {
            var offering = Load<OfferingDefinition>("Iron Reserve.asset");
            Assert.That(offering.Effects.Count, Is.EqualTo(1));
            var modify = offering.Effects[0] as ModifyStatEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(EffectStatTarget.MaximumHealth));
            Assert.That(modify.Value, Is.EqualTo(20f).Within(0.001f));
        }

        [Test]
        public void DeepReservoir_RaisesMaxManaAndRestores()
        {
            var offering = Load<StatUpgradeOffering>("Deep Reservoir.asset");
            Assert.That(offering.Kind, Is.EqualTo(OfferingKind.Sustain));
            Assert.That(offering.Effects.Count, Is.EqualTo(2));
            var modify = offering.Effects[0] as ModifyStatEffectTemplate;
            var restore = offering.Effects[1] as RestoreManaEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(EffectStatTarget.MaximumMana));
            Assert.That(modify.Value, Is.EqualTo(20f).Within(0.001f));
            Assert.That(restore, Is.Not.Null);
            Assert.That(restore.Amount, Is.EqualTo(20f).Within(0.001f));
        }

        [Test]
        public void FleetFooting_AddsMoveSpeed()
        {
            var offering = Load<StatUpgradeOffering>("Fleet Footing.asset");
            Assert.That(offering.Kind, Is.EqualTo(OfferingKind.StatUpgrade));
            var modify = offering.Effects[0] as ModifyStatEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(EffectStatTarget.MoveSpeed));
            Assert.That(modify.Value, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void ArcSurge_AddsAbilityDamage()
        {
            var offering = Load<AbilityCooldownUpgradeOffering>("Arc Surge.asset");
            var modify = offering.Effects[0] as ModifyStatEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(EffectStatTarget.AbilityDamage));
            Assert.That(modify.Value, Is.EqualTo(10f).Within(0.001f));
        }

        [Test]
        public void ThriftyCast_ReducesAbilityCost()
        {
            var offering = Load<AbilityCooldownUpgradeOffering>("Thrifty Cast.asset");
            var cost = offering.Effects[0] as ReduceAbilityCostEffectTemplate;
            Assert.That(cost, Is.Not.Null);
            Assert.That(cost.Amount, Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void QuickHands_ReducesAttackRecovery()
        {
            var offering = Load<WeaponDamageUpgradeOffering>("Quick Hands.asset");
            var recovery = offering.Effects[0] as ReduceAttackRecoveryEffectTemplate;
            Assert.That(recovery, Is.Not.Null);
            Assert.That(recovery.Amount, Is.EqualTo(0.05f).Within(0.001f));
        }

        private static void AssertHeal(string fileName, float amount)
        {
            var offering = Load<OfferingDefinition>(fileName);
            Assert.That(offering.Effects.Count, Is.EqualTo(1));
            var heal = offering.Effects[0] as HealEffectTemplate;
            Assert.That(heal, Is.Not.Null);
            Assert.That(heal.Amount, Is.EqualTo(amount).Within(0.001f));
        }

        private static void AssertMaxHealthThenHeal(string fileName, float amount)
        {
            var offering = Load<OfferingDefinition>(fileName);
            Assert.That(offering.Effects.Count, Is.EqualTo(2));
            var modify = offering.Effects[0] as ModifyStatEffectTemplate;
            var heal = offering.Effects[1] as HealEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(EffectStatTarget.MaximumHealth));
            Assert.That(modify.Mode, Is.EqualTo(ModifierStackingMode.Additive));
            Assert.That(modify.Value, Is.EqualTo(amount).Within(0.001f));
            Assert.That(heal, Is.Not.Null);
            Assert.That(heal.Amount, Is.EqualTo(amount).Within(0.001f));
        }

        private static T Load<T>(string fileName) where T : UnityEngine.Object
        {
            var path = Folder + fileName;
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(asset, Is.Not.Null, path);
            return asset;
        }
    }
}
