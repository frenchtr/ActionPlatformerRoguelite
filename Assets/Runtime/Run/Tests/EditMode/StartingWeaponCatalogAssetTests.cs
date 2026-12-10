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

            var bow = catalog.Weapons[2];
            Assert.That(bow.Id, Is.EqualTo("bow"));
            Assert.That(bow.DisplayName, Is.EqualTo("Bow"));
            Assert.That(bow.Attack, Is.EqualTo(StartingWeaponAttack.Bow));
            Assert.That(bow.Prefab, Is.Not.Null);
            var prefab = bow.Prefab;
            Assert.That(prefab.GetComponent<Ability>(), Is.Null);
            Assert.That(prefab.GetComponent<WeaponDefense>().ParryRange, Is.EqualTo(3.25f).Within(0.001f));
            Assert.That(prefab.GetComponent<WeaponDefense>().ChipDamageFraction, Is.EqualTo(0.5f).Within(0.001f));
            var shot = prefab.transform.Find(WeaponCast.ShotChildName);
            Assert.That(shot, Is.Not.Null);
            Assert.That(shot.GetComponent<ChargeOnHoldTrigger>().MaxChargeSeconds, Is.EqualTo(0.75f).Within(0.001f));
            Assert.That(shot.GetComponent<BowShot>().FullDamage, Is.EqualTo(12f).Within(0.001f));
            Assert.That(shot.GetComponent<BowShot>().MinDamageFraction, Is.EqualTo(0.35f).Within(0.001f));
            Assert.That(shot.GetComponent<BowShot>().MinSpeed, Is.EqualTo(8f).Within(0.001f));
            Assert.That(shot.GetComponent<BowShot>().MaxSpeed, Is.EqualTo(24f).Within(0.001f));
            Assert.That(shot.GetComponent<TimedRecovery>().Duration, Is.EqualTo(0.35f).Within(0.001f));
            Assert.That(shot.GetComponent<BowPresentation>().LooseClip.name, Is.EqualTo("RangeAttack1"));

            var audio = shot.GetComponent<BowFeedbackAudio>();
            Assert.That(audio.DrawCue.name, Is.EqualTo("Bow Draw"));
            Assert.That(audio.ReleaseCue.name, Is.EqualTo("Bow Release"));
            Assert.That(audio.ImpactCue.name, Is.EqualTo("Bow Impact"));
            Assert.That(audio.SurfaceCue.name, Is.EqualTo("Bow Surface"));
            Assert.That(((AudioClip)audio.DrawCue.Resource).name, Is.EqualTo("Bow_Draw_01"));
            Assert.That(audio.DrawCue.Variants.Count, Is.EqualTo(9));
            Assert.That(((AudioClip)audio.ReleaseCue.Resource).name, Is.EqualTo("Bow_Release_01"));
            Assert.That(audio.ReleaseCue.Variants.Count, Is.EqualTo(9));
            Assert.That(((AudioClip)audio.ImpactCue.Resource).name, Is.EqualTo("Arrow_Impact_Flesh_01"));
            Assert.That(((AudioClip)audio.SurfaceCue.Resource).name, Is.EqualTo("Arrow_Impact_Wood_01"));
            Assert.That(shot.GetComponent<BowHeldProps>().Mesh.vertexCount, Is.GreaterThan(50));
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
