using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapon;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Weapon
{
    public class WeaponAnimationSetPrefabTests
    {
        [Test]
        public void StartingWeaponPrefabs_UseTheirPackAndType()
        {
            AssertSet(
                "Assets/Runtime/Content/Weapon/Shortsword.prefab",
                CharacterAnimationParameters.SwordsmanWeapon,
                "Swordsman@Attack1.",
                "Swordsman@Idle.");
            AssertSet(
                "Assets/Runtime/Content/Weapon/Cleaver.prefab",
                CharacterAnimationParameters.HammerWeapon,
                "Hammer@Attack1_S",
                "Hammer@Idle.");
            AssertSet(
                "Assets/Runtime/Content/Weapon/Greatsword.prefab",
                CharacterAnimationParameters.TwoHandedWeapon,
                "2Handed@Attack1_S",
                "2Handed@Idle.");
            AssertSet(
                "Assets/Runtime/Content/Weapon/Bow.prefab",
                CharacterAnimationParameters.ArcherWeapon,
                "Archer@RangeAttack1.FBX",
                "Archer@Idle1.");
            var greatsword = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Content/Weapon/Greatsword.prefab")
                .GetComponent<WeaponAnimationSet>();
            Assert.That(AssetDatabase.GetAssetPath(greatsword.Block), Does.Contain("2Handed@Block."));
        }

        private static void AssertSet(string path, int weaponType, string attack, string idle)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var set = prefab.GetComponent<WeaponAnimationSet>();
            Assert.That(set, Is.Not.Null, path);
            Assert.That(set.WeaponType, Is.EqualTo(weaponType), path);
            Assert.That(AssetDatabase.GetAssetPath(set.Attack), Does.Contain(attack), path);
            Assert.That(AssetDatabase.GetAssetPath(set.Idle), Does.Contain(idle), path);
            Assert.That(set.SwingStrikeTime, Is.GreaterThan(0f), path);
            Assert.That(set.MoveSwingStrikeTime, Is.GreaterThan(0f), path);
        }
    }
}
