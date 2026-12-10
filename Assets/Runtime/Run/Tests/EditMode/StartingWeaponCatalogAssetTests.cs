using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Run
{
    public class StartingWeaponCatalogAssetTests
    {
        [Test]
        public void Catalog_ListsShortswordThenCleaver()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<StartingWeaponCatalog>(
                "Assets/Runtime/Run/StartingWeapons/Starting Weapon Catalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Weapons.Count, Is.EqualTo(2));

            var sword = catalog.Weapons[0];
            var cleaver = catalog.Weapons[1];
            Assert.That(sword.Id, Is.EqualTo("shortsword"));
            Assert.That(sword.DisplayName, Is.EqualTo("Shortsword"));
            Assert.That(sword.Prefab, Is.Not.Null);
            AssertProfile(sword.Prefab, 0.08f, 0.12f, 0.23f, 14f, 1.3f, 2f, 0f, 3.6f, 0.65f);

            Assert.That(cleaver.Id, Is.EqualTo("cleaver"));
            Assert.That(cleaver.DisplayName, Is.EqualTo("Cleaver"));
            Assert.That(cleaver.Prefab, Is.Not.Null);
            AssertProfile(cleaver.Prefab, 0.24f, 0.2f, 0.58f, 36f, 2.2f, 3.6f, 0.85f, 2.4f, 0.3f);
            Assert.That(
                cleaver.Prefab.GetComponentInChildren<ForwardBoxResolver>(true).ForwardOffset,
                Is.GreaterThan(sword.Prefab.GetComponentInChildren<ForwardBoxResolver>(true).ForwardOffset));
            Assert.That(
                cleaver.Prefab.GetComponentInChildren<ImpactShakeEffect>(true).Force,
                Is.GreaterThan(sword.Prefab.GetComponentInChildren<ImpactShakeEffect>(true).Force));
        }

        private static void AssertProfile(
            GameObject prefab,
            float windup,
            float active,
            float recovery,
            float damage,
            float reach,
            float hitboxX,
            float shake,
            float parryRange,
            float chip)
        {
            Assert.That(prefab.GetComponentInChildren<TimedWindup>(true).Duration, Is.EqualTo(windup).Within(0.001f));
            Assert.That(prefab.GetComponentInChildren<ActiveWindowDelivery>(true).Duration, Is.EqualTo(active).Within(0.001f));
            Assert.That(prefab.GetComponentInChildren<TimedRecovery>(true).Duration, Is.EqualTo(recovery).Within(0.001f));
            Assert.That(prefab.GetComponentInChildren<SwingDamageEffect>(true).Damage, Is.EqualTo(damage).Within(0.001f));
            Assert.That(prefab.GetComponentInChildren<SwingDamageEffect>(true).RiposteMultiplier, Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(prefab.GetComponentInChildren<ForwardBoxResolver>(true).ForwardOffset, Is.EqualTo(reach).Within(0.001f));
            Assert.That(prefab.GetComponentInChildren<ForwardBoxResolver>(true).HitboxSize.x, Is.EqualTo(hitboxX).Within(0.001f));
            Assert.That(prefab.GetComponentInChildren<ImpactShakeEffect>(true).Force, Is.EqualTo(shake).Within(0.001f));
            Assert.That(prefab.GetComponent<WeaponDefense>().ParryRange, Is.EqualTo(parryRange).Within(0.001f));
            Assert.That(prefab.GetComponent<WeaponDefense>().ChipDamageFraction, Is.EqualTo(chip).Within(0.001f));
        }
    }
}
