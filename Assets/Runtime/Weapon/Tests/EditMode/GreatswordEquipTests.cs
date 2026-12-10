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
        public void Equip_StampsGreatsword_AndShortswordRemountsSwordAndShield()
        {
            var player = new GameObject(nameof(Equip_StampsGreatsword_AndShortswordRemountsSwordAndShield));
            player.SetActive(false);
            var weapon = player.AddComponent<WeaponModule>();
            var parry = player.AddComponent<ParryModule>();
            var block = player.AddComponent<BlockModule>();
            var weaponSlot = AddSlot(player.transform, "WeaponSlot", HeldPropSlotId.Weapon, new Vector3(1f, 2f, 3f), Quaternion.Euler(10f, 20f, 30f));
            var armorSlot = AddSlot(player.transform, "ArmorSlot", HeldPropSlotId.Shield, Vector3.zero, Quaternion.identity);
            var authored = new GameObject("AuthoredSword");
            authored.transform.SetParent(weaponSlot, false);
            var sword = new GameObject("SM_Wep_Straightsword_01");
            var shield = new GameObject("SM_Wep_Shield_Heater_01");
            var mesh = new GameObject("SM_Wep_Greatsword_Straight_01");
            var greatsword = Build(
                "Greatsword",
                WeaponProfile.Greatsword,
                Identity(HeldPropSlotId.Weapon, mesh));
            var shortsword = Build(
                "Shortsword",
                WeaponProfile.Shortsword,
                Identity(HeldPropSlotId.Weapon, sword),
                Identity(HeldPropSlotId.Shield, shield));
            var slotPosition = weaponSlot.localPosition;
            var slotRotation = weaponSlot.localRotation;
            player.SetActive(true);

            try
            {
                weapon.Equip(greatsword.Root);

                var profile = WeaponProfile.Greatsword;
                Assert.That(Swing<TimedWindup>(player).Duration, Is.EqualTo(profile.WindupDuration).Within(0.001f));
                Assert.That(Swing<ActiveWindowDelivery>(player).Duration, Is.EqualTo(profile.ActiveDuration).Within(0.001f));
                Assert.That(Swing<TimedRecovery>(player).Duration, Is.EqualTo(profile.RecoveryDuration).Within(0.001f));
                Assert.That(Swing<SwingDamageEffect>(player).Damage, Is.EqualTo(profile.Damage).Within(0.001f));
                Assert.That(Swing<ImpactShakeEffect>(player).Force, Is.EqualTo(profile.ImpactShake).Within(0.001f));
                Assert.That(parry.ParryRange, Is.EqualTo(profile.ParryRange).Within(0.001f));
                Assert.That(block.ChipDamageFraction, Is.EqualTo(profile.ChipDamageFraction).Within(0.001f));
                Assert.That(authored == null, Is.True);
                Assert.That(weaponSlot.localPosition, Is.EqualTo(slotPosition));
                Assert.That(weaponSlot.localRotation, Is.EqualTo(slotRotation));
                Assert.That(armorSlot.localPosition, Is.EqualTo(Vector3.zero));
                Assert.That(armorSlot.childCount, Is.EqualTo(0));
                AssertHeld(weaponSlot, mesh.name, Vector3.zero, Quaternion.identity, Vector3.one);

                weapon.Equip(shortsword.Root);

                var shortProfile = WeaponProfile.Shortsword;
                Assert.That(Swing<TimedWindup>(player).Duration, Is.EqualTo(shortProfile.WindupDuration).Within(0.001f));
                Assert.That(Swing<SwingDamageEffect>(player).Damage, Is.EqualTo(shortProfile.Damage).Within(0.001f));
                Assert.That(parry.ParryRange, Is.EqualTo(shortProfile.ParryRange).Within(0.001f));
                Assert.That(block.ChipDamageFraction, Is.EqualTo(shortProfile.ChipDamageFraction).Within(0.001f));
                Assert.That(weaponSlot.Find(mesh.name), Is.Null);
                Assert.That(weaponSlot.localPosition, Is.EqualTo(slotPosition));
                Assert.That(weaponSlot.localRotation, Is.EqualTo(slotRotation));
                AssertHeld(weaponSlot, sword.name, Vector3.zero, Quaternion.identity, Vector3.one);
                AssertHeld(armorSlot, shield.name, Vector3.zero, Quaternion.identity, Vector3.one);
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(sword);
                Object.DestroyImmediate(shield);
                Object.DestroyImmediate(mesh);
                greatsword.Destroy();
                shortsword.Destroy();
            }
        }

        [Test]
        public void Equip_AppliesPieceLocalPose()
        {
            var player = new GameObject(nameof(Equip_AppliesPieceLocalPose));
            player.SetActive(false);
            var weapon = player.AddComponent<WeaponModule>();
            var weaponSlot = AddSlot(player.transform, "WeaponSlot", HeldPropSlotId.Weapon, Vector3.zero, Quaternion.identity);
            var mesh = new GameObject("OffsetBlade");
            var position = new Vector3(0.25f, -0.1f, 0.4f);
            var rotation = Quaternion.Euler(10f, 20f, 30f);
            var scale = new Vector3(2f, 2f, 2f);
            var built = Build(
                "Offset",
                WeaponProfile.Shortsword,
                new HeldPropLoadout.Piece(HeldPropSlotId.Weapon, mesh, position, new Vector3(10f, 20f, 30f), scale));
            player.SetActive(true);

            try
            {
                weapon.Equip(built.Root);
                AssertHeld(weaponSlot, mesh.name, position, rotation, scale);
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(mesh);
                built.Destroy();
            }
        }

        [Test]
        public void Equip_CleaverRemountsSwordAndShield()
        {
            var player = new GameObject(nameof(Equip_CleaverRemountsSwordAndShield));
            player.SetActive(false);
            var weapon = player.AddComponent<WeaponModule>();
            var weaponSlot = AddSlot(player.transform, "WeaponSlot", HeldPropSlotId.Weapon, Vector3.zero, Quaternion.identity);
            var armorSlot = AddSlot(player.transform, "ArmorSlot", HeldPropSlotId.Shield, Vector3.zero, Quaternion.identity);
            var sword = new GameObject("SM_Wep_Straightsword_01");
            var shield = new GameObject("SM_Wep_Shield_Heater_01");
            var mesh = new GameObject("SM_Wep_Greatsword_Straight_01");
            var greatsword = Build(
                "Greatsword",
                WeaponProfile.Greatsword,
                Identity(HeldPropSlotId.Weapon, mesh));
            var cleaver = Build(
                "Cleaver",
                WeaponProfile.Cleaver,
                Identity(HeldPropSlotId.Weapon, sword),
                Identity(HeldPropSlotId.Shield, shield));
            player.SetActive(true);

            try
            {
                weapon.Equip(greatsword.Root);
                weapon.Equip(cleaver.Root);

                Assert.That(Swing<SwingDamageEffect>(player).Damage, Is.EqualTo(WeaponProfile.Cleaver.Damage).Within(0.001f));
                Assert.That(weaponSlot.Find(mesh.name), Is.Null);
                AssertHeld(weaponSlot, sword.name, Vector3.zero, Quaternion.identity, Vector3.one);
                AssertHeld(armorSlot, shield.name, Vector3.zero, Quaternion.identity, Vector3.one);
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(sword);
                Object.DestroyImmediate(shield);
                Object.DestroyImmediate(mesh);
                greatsword.Destroy();
                cleaver.Destroy();
            }
        }

        private static void AssertHeld(
            Transform slot,
            string meshName,
            Vector3 position,
            Quaternion rotation,
            Vector3 scale)
        {
            Assert.That(slot.childCount, Is.EqualTo(1));
            var held = slot.GetChild(0);
            Assert.That(held.name, Is.EqualTo(meshName));
            Assert.That(held.gameObject.activeSelf, Is.True);
            Assert.That(held.localPosition, Is.EqualTo(position));
            Assert.That(Quaternion.Angle(held.localRotation, rotation), Is.EqualTo(0f).Within(0.01f));
            Assert.That(held.localScale, Is.EqualTo(scale));
        }

        private static Transform AddSlot(
            Transform player,
            string name,
            HeldPropSlotId id,
            Vector3 position,
            Quaternion rotation)
        {
            var slot = new GameObject(name).transform;
            slot.SetParent(player, false);
            slot.localPosition = position;
            slot.localRotation = rotation;
            slot.gameObject.AddComponent<HeldPropSlot>().SetId(id);
            return slot;
        }

        private static HeldPropLoadout.Piece Identity(HeldPropSlotId slot, GameObject mesh)
        {
            return new HeldPropLoadout.Piece(slot, mesh, Vector3.zero, Vector3.zero, Vector3.one);
        }

        private static T Swing<T>(GameObject player) where T : Component
        {
            return player.GetComponentInChildren<T>(true);
        }

        private static BuiltWeapon Build(string name, WeaponProfile profile, params HeldPropLoadout.Piece[] pieces)
        {
            var root = new GameObject(name);
            WeaponCast.ApplyProfile(root, profile);
            root.AddComponent<HeldPropLoadout>().SetPieces(pieces);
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
