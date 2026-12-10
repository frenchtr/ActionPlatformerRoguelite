using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Weapon
{
    public class GreatswordEquipTests
    {
        [Test]
        public void Equip_StampsGreatsword_AndShortswordRestoresTheSwordAndShield()
        {
            var player = new GameObject(nameof(Equip_StampsGreatsword_AndShortswordRestoresTheSwordAndShield));
            player.SetActive(false);
            var weapon = player.AddComponent<WeaponModule>();
            var parry = player.AddComponent<ParryModule>();
            var block = player.AddComponent<BlockModule>();
            var weaponSlot = new GameObject("WeaponSlot").transform;
            weaponSlot.SetParent(player.transform, false);
            weaponSlot.localPosition = new Vector3(1f, 2f, 3f);
            weaponSlot.localRotation = Quaternion.Euler(10f, 20f, 30f);
            var sword = new GameObject("SM_Wep_Straightsword_01");
            sword.transform.SetParent(weaponSlot, false);
            var armorSlot = new GameObject("ArmorSlot").transform;
            armorSlot.SetParent(player.transform, false);
            var shield = new GameObject("SM_Wep_Shield_Heater_01");
            shield.transform.SetParent(armorSlot, false);

            var mesh = new GameObject("SM_Wep_Greatsword_Straight_01");
            var greatsword = Build("Greatsword", WeaponProfile.Greatsword, mesh);
            var shortsword = Build("Shortsword", WeaponProfile.Shortsword, null);
            var slotPosition = weaponSlot.localPosition;
            var slotRotation = weaponSlot.localRotation;
            player.SetActive(true);

            weapon.Equip(greatsword.Root);

            var profile = WeaponProfile.Greatsword;
            Assert.That(Swing<TimedWindup>(player).Duration, Is.EqualTo(profile.WindupDuration).Within(0.001f));
            Assert.That(Swing<ActiveWindowDelivery>(player).Duration, Is.EqualTo(profile.ActiveDuration).Within(0.001f));
            Assert.That(Swing<TimedRecovery>(player).Duration, Is.EqualTo(profile.RecoveryDuration).Within(0.001f));
            Assert.That(Swing<SwingDamageEffect>(player).Damage, Is.EqualTo(profile.Damage).Within(0.001f));
            Assert.That(Swing<ImpactShakeEffect>(player).Force, Is.EqualTo(profile.ImpactShake).Within(0.001f));
            Assert.That(parry.ParryRange, Is.EqualTo(profile.ParryRange).Within(0.001f));
            Assert.That(block.ChipDamageFraction, Is.EqualTo(profile.ChipDamageFraction).Within(0.001f));
            Assert.That(sword.activeSelf, Is.False);
            Assert.That(shield.activeSelf, Is.False);
            Assert.That(weaponSlot.localPosition, Is.EqualTo(slotPosition));
            Assert.That(weaponSlot.localRotation, Is.EqualTo(slotRotation));
            Assert.That(armorSlot.localPosition, Is.EqualTo(Vector3.zero));
            var held = weaponSlot.Find(mesh.name);
            Assert.That(held, Is.Not.Null);
            Assert.That(held.gameObject.activeSelf, Is.True);
            Assert.That(held.localPosition, Is.EqualTo(Vector3.zero));

            weapon.Equip(shortsword.Root);

            var shortProfile = WeaponProfile.Shortsword;
            Assert.That(Swing<TimedWindup>(player).Duration, Is.EqualTo(shortProfile.WindupDuration).Within(0.001f));
            Assert.That(Swing<SwingDamageEffect>(player).Damage, Is.EqualTo(shortProfile.Damage).Within(0.001f));
            Assert.That(parry.ParryRange, Is.EqualTo(shortProfile.ParryRange).Within(0.001f));
            Assert.That(block.ChipDamageFraction, Is.EqualTo(shortProfile.ChipDamageFraction).Within(0.001f));
            Assert.That(sword.activeSelf, Is.True);
            Assert.That(shield.activeSelf, Is.True);
            Assert.That(weaponSlot.Find(mesh.name), Is.Null);
            Assert.That(weaponSlot.localPosition, Is.EqualTo(slotPosition));
            Assert.That(weaponSlot.localRotation, Is.EqualTo(slotRotation));

            Object.DestroyImmediate(player);
            Object.DestroyImmediate(mesh);
            greatsword.Destroy();
            shortsword.Destroy();
        }

        private static T Swing<T>(GameObject player) where T : Component
        {
            return player.GetComponentInChildren<T>(true);
        }

        private static BuiltWeapon Build(string name, WeaponProfile profile, GameObject mesh)
        {
            var root = new GameObject(name);
            WeaponCast.ApplyProfile(root, profile);
            if (mesh != null)
            {
                var props = root.AddComponent<GreatswordHeldProps>();
                var field = typeof(GreatswordHeldProps).GetField(
                    "meshPrefab",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                field.SetValue(props, mesh);
            }

            return new BuiltWeapon(root);
        }

        private readonly struct BuiltWeapon
        {
            public BuiltWeapon(GameObject root)
            {
                this.Root = root;
            }

            public GameObject Root { get; }

            public void Destroy()
            {
                if (this.Root != null)
                {
                    Object.DestroyImmediate(this.Root);
                }
            }
        }
    }
}
