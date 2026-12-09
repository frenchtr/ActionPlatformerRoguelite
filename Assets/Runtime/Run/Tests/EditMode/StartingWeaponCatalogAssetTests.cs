using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Run
{
    public class StartingWeaponCatalogAssetTests
    {
        [Test]
        public void Catalog_ListsStarterSwordThenPlaceholderCleaver()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<StartingWeaponCatalog>(
                "Assets/Runtime/Run/StartingWeapons/Starting Weapon Catalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Weapons.Count, Is.EqualTo(2));

            var sword = catalog.Weapons[0];
            var cleaver = catalog.Weapons[1];
            Assert.That(sword.Id, Is.EqualTo("starter_weapon"));
            Assert.That(sword.DisplayName, Is.EqualTo("Starter Sword"));
            Assert.That(sword.Damage, Is.EqualTo(14f).Within(0.001f));
            Assert.That(sword.RecoveryDuration, Is.EqualTo(0.23f).Within(0.001f));

            Assert.That(cleaver.Id, Is.EqualTo("placeholder_cleaver"));
            Assert.That(cleaver.DisplayName, Is.EqualTo("Placeholder Cleaver"));
            Assert.That(cleaver.Damage, Is.EqualTo(28f).Within(0.001f));
            Assert.That(cleaver.RecoveryDuration, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(cleaver.HitboxForwardOffset, Is.GreaterThan(sword.HitboxForwardOffset));
        }
    }
}
