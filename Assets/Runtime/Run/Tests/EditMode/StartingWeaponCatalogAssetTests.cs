using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Run
{
    public class StartingWeaponCatalogAssetTests
    {
        [Test]
        public void Catalog_ListsShortswordCleaverThenBow()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<StartingWeaponCatalog>(
                "Assets/Runtime/Run/StartingWeapons/Starting Weapon Catalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Weapons.Count, Is.EqualTo(3));

            var sword = catalog.Weapons[0];
            var cleaver = catalog.Weapons[1];
            Assert.That(sword.Id, Is.EqualTo("shortsword"));
            Assert.That(sword.DisplayName, Is.EqualTo("Shortsword"));
            Assert.That(sword.Damage, Is.EqualTo(14f).Within(0.001f));
            Assert.That(sword.RecoveryDuration, Is.EqualTo(0.23f).Within(0.001f));
            Assert.That(sword.ImpactShake, Is.EqualTo(0f).Within(0.001f));

            Assert.That(cleaver.Id, Is.EqualTo("cleaver"));
            Assert.That(cleaver.DisplayName, Is.EqualTo("Cleaver"));
            Assert.That(cleaver.Damage, Is.EqualTo(36f).Within(0.001f));
            Assert.That(cleaver.RecoveryDuration, Is.EqualTo(0.58f).Within(0.001f));
            Assert.That(cleaver.HitboxForwardOffset, Is.GreaterThan(sword.HitboxForwardOffset));
            Assert.That(cleaver.ImpactShake, Is.GreaterThan(sword.ImpactShake));

            var bow = catalog.Weapons[2];
            Assert.That(bow.Id, Is.EqualTo("bow"));
            Assert.That(bow.DisplayName, Is.EqualTo("Bow"));
            Assert.That(bow.Attack, Is.EqualTo(StartingWeaponAttack.Bow));
            Assert.That(bow.Damage, Is.EqualTo(12f).Within(0.001f));
            Assert.That(bow.MaxDrawSeconds, Is.EqualTo(0.75f).Within(0.001f));
            Assert.That(bow.MinDamageFraction, Is.EqualTo(0.35f).Within(0.001f));
            Assert.That(bow.RecoveryDuration, Is.EqualTo(0.35f).Within(0.001f));
            Assert.That(bow.MaxArrowSpeed, Is.GreaterThan(bow.MinArrowSpeed));
            Assert.That(bow.BowPrefab, Is.Not.Null);
        }
    }
}
