using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class OfferingAssetTests
    {
        private const string Folder = "Assets/Runtime/Content/Offerings/";

        [Test]
        public void EveryHeal_AssetNameMatchesDisplayName()
        {
            var guids = UnityEditor.AssetDatabase.FindAssets("t:HealOffering", new[] { Folder.TrimEnd('/') });
            Assert.That(guids.Length, Is.GreaterThan(0));
            for (var i = 0; i < guids.Length; i++)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                var offering = Load<HealOffering>(System.IO.Path.GetFileName(path));
                Assert.That(offering.name, Is.EqualTo(offering.DisplayName), path);
            }
        }

        [Test]
        public void VitalSurge_Heals()
        {
            AssertHeal("Healing Draught.asset", 12f);
        }

        [Test]
        public void Mending_Heals()
        {
            AssertHeal("Lay on Hands.asset", 10f);
        }

        [Test]
        public void SecondWind_Heals()
        {
            AssertHeal("Second Wind.asset", 20f);
        }

        [Test]
        public void Fortify_RaisesMaxHealthThenHeals()
        {
            AssertMaxHealthThenHeal("Knight's Oath.asset", 20f);
        }

        [Test]
        public void IronSkin_RaisesMaxHealthThenHeals()
        {
            AssertMaxHealthThenHeal("Ironhide.asset", 12f);
        }

        [Test]
        public void SharpenedEdge_AddsWeaponDamage()
        {
            var offering = Load<WeaponDamageBoon>("Honed Blade.asset");
            Assert.That(offering.Effects.Count, Is.EqualTo(1));
            var modify = offering.Effects[0] as ModifyStatEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(EffectStatTarget.WeaponDamage));
            Assert.That(modify.Mode, Is.EqualTo(ModifierStackingMode.Additive));
            Assert.That(modify.Value, Is.EqualTo(3f).Within(0.001f));
        }

        [Test]
        public void QuickenedFocus_ReducesCooldown()
        {
            var offering = Load<AbilityCooldownBoon>("Quickcast.asset");
            Assert.That(offering.Effects.Count, Is.EqualTo(1));
            var cooldown = offering.Effects[0] as ReduceAbilityCooldownEffectTemplate;
            Assert.That(cooldown, Is.Not.Null);
            Assert.That(cooldown.Amount, Is.EqualTo(0.15f).Within(0.001f));
        }

        [Test]
        public void IronReserve_RaisesMaxHealthWithoutHeal()
        {
            var offering = Load<MaxHealthBoon>("Endurance.asset");
            Assert.That(offering.Effects.Count, Is.EqualTo(1));
            var modify = offering.Effects[0] as ModifyStatEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(EffectStatTarget.MaximumHealth));
            Assert.That(modify.Value, Is.EqualTo(15f).Within(0.001f));
        }

        [Test]
        public void DeepReservoir_RaisesMaxManaAndRestores()
        {
            var offering = Load<StatUpgradeBoon>("Mana Font.asset");
            Assert.That(offering.Kind, Is.EqualTo(BoonKind.StatUpgrade));
            Assert.That(offering.Effects.Count, Is.EqualTo(2));
            var modify = offering.Effects[0] as ModifyStatEffectTemplate;
            var restore = offering.Effects[1] as RestoreManaEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(EffectStatTarget.MaximumMana));
            Assert.That(modify.Value, Is.EqualTo(5f).Within(0.001f));
            Assert.That(restore, Is.Not.Null);
            Assert.That(restore.Amount, Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void FleetFooting_AddsMoveSpeed()
        {
            var offering = Load<StatUpgradeBoon>("Scout.asset");
            Assert.That(offering.Kind, Is.EqualTo(BoonKind.StatUpgrade));
            var modify = offering.Effects[0] as ModifyStatEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(EffectStatTarget.MoveSpeed));
            Assert.That(modify.Value, Is.EqualTo(0.5f).Within(0.001f));
        }

        [Test]
        public void ArcSurge_AddsAbilityDamage()
        {
            var offering = Load<AbilityCooldownBoon>("Evoker.asset");
            var modify = offering.Effects[0] as ModifyStatEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(EffectStatTarget.AbilityDamage));
            Assert.That(modify.Value, Is.EqualTo(6f).Within(0.001f));
        }

        [Test]
        public void ThriftyCast_ReducesAbilityCost()
        {
            var offering = Load<AbilityCooldownBoon>("Frugal Mage.asset");
            var cost = offering.Effects[0] as ReduceAbilityCostEffectTemplate;
            Assert.That(cost, Is.Not.Null);
            Assert.That(cost.Amount, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void QuickHands_ReducesAttackRecovery()
        {
            var offering = Load<WeaponDamageBoon>("Flurry.asset");
            var recovery = offering.Effects[0] as ReduceAttackRecoveryEffectTemplate;
            Assert.That(recovery, Is.Not.Null);
            Assert.That(recovery.Amount, Is.EqualTo(0.02f).Within(0.001f));
        }

        [Test]
        public void SwiftDraw_ReducesAttackWindup_AndJoinsTheWeaponPool()
        {
            var offering = Load<WeaponDamageBoon>("Quick Draw.asset");
            Assert.That(offering.Kind, Is.EqualTo(BoonKind.WeaponUpgrade));
            var windup = offering.Effects[0] as ReduceAttackWindupEffectTemplate;
            Assert.That(windup, Is.Not.Null);
            Assert.That(windup.Amount, Is.EqualTo(0.02f).Within(0.001f));

            var provider = Load<StaticBoonProvider>("Weapon Upgrade Provider.asset");
            var offerings = new UnityEditor.SerializedObject(provider).FindProperty("offerings");
            var listed = false;
            for (var i = 0; i < offerings.arraySize; i++)
            {
                if (offerings.GetArrayElementAtIndex(i).objectReferenceValue == offering)
                {
                    listed = true;
                }
            }

            Assert.That(listed, Is.True);
        }

        [Test]
        public void ScholarMark_RaisesXpGain()
        {
            var offering = Load<StatUpgradeBoon>("Scholar.asset");
            var modify = offering.Effects[0] as ModifyStatEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(EffectStatTarget.XpGainMultiplier));
            Assert.That(modify.Value, Is.EqualTo(0.05f).Within(0.001f));
        }

        [Test]
        public void MerchantBadge_ReducesShopPrices()
        {
            var offering = Load<StatUpgradeBoon>("Haggler.asset");
            var modify = offering.Effects[0] as ModifyStatEffectTemplate;
            Assert.That(modify, Is.Not.Null);
            Assert.That(modify.StatTarget, Is.EqualTo(EffectStatTarget.ShopPriceMultiplier));
            Assert.That(modify.Value, Is.EqualTo(-0.05f).Within(0.001f));
        }

        [Test]
        public void BloodSiphon_RegistersWeaponHitSustain()
        {
            var offering = Load<StatUpgradeBoon>("Leech.asset");
            var sustain = offering.Effects[0] as RegisterSustainOnWeaponHitEffectTemplate;
            Assert.That(sustain, Is.Not.Null);
            Assert.That(sustain.HealthAmount, Is.EqualTo(1f).Within(0.001f));
            Assert.That(sustain.ManaAmount, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void LivingWell_AddsHealthRegen()
        {
            var offering = Load<StatUpgradeBoon>("Spring.asset");
            var regen = offering.Effects[0] as AddHealthRegenEffectTemplate;
            Assert.That(regen, Is.Not.Null);
            Assert.That(regen.HealthPerSecond, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void HardenedHide_AddsDamageReduction()
        {
            var offering = Load<StatUpgradeBoon>("Stoneskin.asset");
            var reduction = offering.Effects[0] as AddIncomingDamageReductionEffectTemplate;
            Assert.That(reduction, Is.Not.Null);
            Assert.That(reduction.ReductionFraction, Is.EqualTo(0.03f).Within(0.001f));
        }

        private static void AssertHeal(string fileName, float amount)
        {
            var offering = Load<HealOffering>(fileName);
            Assert.That(offering.Effects.Count, Is.EqualTo(1));
            var heal = offering.Effects[0] as HealEffectTemplate;
            Assert.That(heal, Is.Not.Null);
            Assert.That(heal.Amount, Is.EqualTo(amount).Within(0.001f));
        }

        private static void AssertMaxHealthThenHeal(string fileName, float amount)
        {
            var offering = Load<MaxHealthBoon>(fileName);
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
