using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;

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
            Assert.That(sword.Damage, Is.EqualTo(14f).Within(0.001f));
            Assert.That(sword.RecoveryDuration, Is.EqualTo(0.23f).Within(0.001f));
            Assert.That(sword.ImpactShake, Is.EqualTo(0f).Within(0.001f));

            Assert.That(cleaver.Id, Is.EqualTo("cleaver"));
            Assert.That(cleaver.DisplayName, Is.EqualTo("Cleaver"));
            Assert.That(cleaver.Damage, Is.EqualTo(36f).Within(0.001f));
            Assert.That(cleaver.RecoveryDuration, Is.EqualTo(0.58f).Within(0.001f));
            Assert.That(cleaver.HitboxForwardOffset, Is.GreaterThan(sword.HitboxForwardOffset));
            Assert.That(cleaver.ImpactShake, Is.GreaterThan(sword.ImpactShake));
        }
    }
}
