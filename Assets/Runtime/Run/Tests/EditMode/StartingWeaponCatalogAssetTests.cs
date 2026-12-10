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
        public void Catalog_ListsShortswordCleaverThenGreatsword()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<StartingWeaponCatalog>(
                "Assets/Runtime/Run/StartingWeapons/Starting Weapon Catalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Weapons.Count, Is.EqualTo(3));

            var sword = catalog.Weapons[0];
            var cleaver = catalog.Weapons[1];
            var greatsword = catalog.Weapons[2];
            Assert.That(sword.Id, Is.EqualTo("shortsword"));
            Assert.That(sword.DisplayName, Is.EqualTo("Shortsword"));
            Assert.That(sword.Prefab, Is.Not.Null);
            AssertProfile(sword.Prefab, 0.05f, 0.10f, 0.16f, 14f, 1.15f, 1.6f, 0f, 3.8f, 0.7f, 1.75f);

            Assert.That(cleaver.Id, Is.EqualTo("cleaver"));
            Assert.That(cleaver.DisplayName, Is.EqualTo("Cleaver"));
            Assert.That(cleaver.Prefab, Is.Not.Null);
            AssertProfile(cleaver.Prefab, 0.30f, 0.16f, 0.64f, 36f, 2.4f, 3.4f, 1f, 2f, 0.25f, 1.25f);
            Assert.That(
                cleaver.Prefab.GetComponentInChildren<ForwardBoxResolver>(true).ForwardOffset,
                Is.GreaterThan(sword.Prefab.GetComponentInChildren<ForwardBoxResolver>(true).ForwardOffset));
            Assert.That(
                cleaver.Prefab.GetComponentInChildren<ImpactShakeEffect>(true).Force,
                Is.GreaterThan(sword.Prefab.GetComponentInChildren<ImpactShakeEffect>(true).Force));

            Assert.That(greatsword.Id, Is.EqualTo("greatsword"));
            Assert.That(greatsword.DisplayName, Is.EqualTo("Greatsword"));
            Assert.That(
                greatsword.Description,
                Is.EqualTo("A slow overhead with the longest windup. The hit reaches farthest and hits hardest. It parries poorly."));
            Assert.That(greatsword.Prefab, Is.Not.Null);
            AssertProfile(greatsword.Prefab, 0.55f, 0.22f, 0.90f, 58f, 3.2f, 4.0f, 1.75f, 1.4f, 0.4f, 1.1f);
            Assert.That(LeadingEdge(greatsword.Prefab), Is.GreaterThan(LeadingEdge(cleaver.Prefab)));
            Assert.That(
                greatsword.Prefab.GetComponentInChildren<SwingDamageEffect>(true).Damage,
                Is.GreaterThan(cleaver.Prefab.GetComponentInChildren<SwingDamageEffect>(true).Damage));
            Assert.That(
                greatsword.Prefab.GetComponentInChildren<TimedWindup>(true).Duration,
                Is.GreaterThan(cleaver.Prefab.GetComponentInChildren<TimedWindup>(true).Duration));
            Assert.That(
                greatsword.Prefab.GetComponentInChildren<ImpactShakeEffect>(true).Force,
                Is.GreaterThan(cleaver.Prefab.GetComponentInChildren<ImpactShakeEffect>(true).Force));
            Assert.That(
                greatsword.Prefab.GetComponent<WeaponDefense>().ParryRange,
                Is.LessThan(cleaver.Prefab.GetComponent<WeaponDefense>().ParryRange));
            AssertHeldProps(sword.Prefab, "SM_Wep_Straightsword_01", "SM_Wep_Shield_Heater_01");
            AssertHeldProps(cleaver.Prefab, "SM_Wep_Straightsword_01", "SM_Wep_Shield_Heater_01");
            AssertHeldProps(greatsword.Prefab, "SM_Wep_Greatsword_Straight_01");
        }

        private static void AssertHeldProps(GameObject prefab, params string[] meshNames)
        {
            var loadout = prefab.GetComponent<HeldPropLoadout>();
            Assert.That(loadout, Is.Not.Null, prefab.name);
            Assert.That(loadout.Pieces.Count, Is.EqualTo(meshNames.Length), prefab.name);
            for (var i = 0; i < meshNames.Length; i++)
            {
                var piece = loadout.Pieces[i];
                Assert.That(piece.Prefab, Is.Not.Null, prefab.name);
                Assert.That(piece.Prefab.name, Is.EqualTo(meshNames[i]));
                Assert.That(piece.LocalPosition, Is.EqualTo(Vector3.zero));
                Assert.That(piece.LocalEulerAngles, Is.EqualTo(Vector3.zero));
                Assert.That(piece.LocalScale, Is.EqualTo(Vector3.one));
            }

            Assert.That(loadout.Pieces[0].Slot, Is.EqualTo(HeldPropSlotId.Weapon));
            if (meshNames.Length > 1)
            {
                Assert.That(loadout.Pieces[1].Slot, Is.EqualTo(HeldPropSlotId.Shield));
            }
        }

        private static float LeadingEdge(GameObject prefab)
        {
            var resolver = prefab.GetComponentInChildren<ForwardBoxResolver>(true);
            return resolver.ForwardOffset + (resolver.HitboxSize.x * 0.5f);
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
            float chip,
            float riposte)
        {
            Assert.That(prefab.GetComponentInChildren<TimedWindup>(true).Duration, Is.EqualTo(windup).Within(0.001f));
            Assert.That(prefab.GetComponentInChildren<ActiveWindowDelivery>(true).Duration, Is.EqualTo(active).Within(0.001f));
            Assert.That(prefab.GetComponentInChildren<TimedRecovery>(true).Duration, Is.EqualTo(recovery).Within(0.001f));
            Assert.That(prefab.GetComponentInChildren<SwingDamageEffect>(true).Damage, Is.EqualTo(damage).Within(0.001f));
            Assert.That(prefab.GetComponentInChildren<SwingDamageEffect>(true).RiposteMultiplier, Is.EqualTo(riposte).Within(0.001f));
            Assert.That(prefab.GetComponentInChildren<ForwardBoxResolver>(true).ForwardOffset, Is.EqualTo(reach).Within(0.001f));
            Assert.That(prefab.GetComponentInChildren<ForwardBoxResolver>(true).HitboxSize.x, Is.EqualTo(hitboxX).Within(0.001f));
            Assert.That(prefab.GetComponentInChildren<ImpactShakeEffect>(true).Force, Is.EqualTo(shake).Within(0.001f));
            Assert.That(prefab.GetComponent<WeaponDefense>().ParryRange, Is.EqualTo(parryRange).Within(0.001f));
            Assert.That(prefab.GetComponent<WeaponDefense>().ChipDamageFraction, Is.EqualTo(chip).Within(0.001f));
        }
    }
}
