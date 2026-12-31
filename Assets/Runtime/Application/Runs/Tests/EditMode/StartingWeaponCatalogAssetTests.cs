using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Runs
{
    public class StartingWeaponCatalogAssetTests
    {
        [Test]
        public void Catalog_ListsShortswordCleaverGreatswordThenBow()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<StartingWeaponCatalog>(
                "Assets/Runtime/Content/Runs/StartingWeapons/Starting Weapon Catalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Weapons.Count, Is.EqualTo(4));

            var sword = catalog.Weapons[0];
            var cleaver = catalog.Weapons[1];
            var greatsword = catalog.Weapons[2];
            Assert.That(sword.Id, Is.EqualTo("shortsword"));
            Assert.That(sword.DisplayName, Is.EqualTo("Shortsword"));
            Assert.That(sword.Prefab, Is.Not.Null);
            AssertProfile(sword.Prefab, 0.05f, 0.10f, 0.16f, 35f, 1.15f, 1.6f, 0f, 3.8f, 0.7f, 1.75f);

            Assert.That(cleaver.Id, Is.EqualTo("cleaver"));
            Assert.That(cleaver.DisplayName, Is.EqualTo("Cleaver"));
            Assert.That(cleaver.Prefab, Is.Not.Null);
            AssertProfile(cleaver.Prefab, 0.30f, 0.16f, 0.64f, 90f, 2.4f, 3.4f, 1f, 2f, 0.25f, 1.25f);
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
                greatsword.Prefab.GetComponentInChildren<TimedWindup>(true).Duration,
                Is.GreaterThan(cleaver.Prefab.GetComponentInChildren<TimedWindup>(true).Duration));
            Assert.That(
                greatsword.Prefab.GetComponentInChildren<ImpactShakeEffect>(true).Force,
                Is.GreaterThan(cleaver.Prefab.GetComponentInChildren<ImpactShakeEffect>(true).Force));
            Assert.That(
                greatsword.Prefab.GetComponent<WeaponDefense>().ParryRange,
                Is.LessThan(cleaver.Prefab.GetComponent<WeaponDefense>().ParryRange));
            AssertHeldProps(sword.Prefab, "Straightsword", "HeaterShield");
            AssertHeldProps(cleaver.Prefab, "Straightsword", "HeaterShield");
            AssertHeldProps(greatsword.Prefab, "Greatsword");

            var bow = catalog.Weapons[3];
            Assert.That(bow.Id, Is.EqualTo("bow"));
            Assert.That(bow.DisplayName, Is.EqualTo("Bow"));
            Assert.That(bow.Attack, Is.EqualTo(StartingWeaponAttack.Bow));
            Assert.That(bow.Prefab, Is.Not.Null);
            var prefab = bow.Prefab;
            Assert.That(prefab.GetComponent<Ability>(), Is.Null);
            Assert.That(prefab.GetComponent<WeaponDefense>().ParryRange, Is.EqualTo(0f).Within(0.001f));
            Assert.That(prefab.GetComponent<WeaponDefense>().ChipDamageFraction, Is.EqualTo(1f).Within(0.001f));
            var shot = prefab.transform.Find(WeaponCast.ShotChildName);
            Assert.That(shot, Is.Not.Null);
            Assert.That(shot.GetComponent<ChargeOnHoldTrigger>().MaxChargeSeconds, Is.EqualTo(0.75f).Within(0.001f));
            Assert.That(shot.GetComponent<BowShot>().FullDamage, Is.EqualTo(30f).Within(0.001f));
            Assert.That(shot.GetComponent<BowShot>().MinDamageFraction, Is.EqualTo(0.35f).Within(0.001f));
            Assert.That(shot.GetComponent<BowShot>().DamageFraction(0f), Is.EqualTo(0.35f).Within(0.001f));
            Assert.That(shot.GetComponent<BowShot>().DamageFraction(0.5f), Is.EqualTo(0.675f).Within(0.001f));
            Assert.That(shot.GetComponent<BowShot>().DamageFraction(1f), Is.EqualTo(1f).Within(0.001f));
            Assert.That(shot.GetComponent<BowShot>().MinSpeed, Is.EqualTo(16f).Within(0.001f));
            Assert.That(shot.GetComponent<BowShot>().MaxSpeed, Is.EqualTo(48f).Within(0.001f));
            Assert.That(shot.GetComponent<TimedRecovery>().Duration, Is.EqualTo(0.35f).Within(0.001f));
            Assert.That(shot.GetComponent<BowPresentation>().LooseClip.name, Is.EqualTo("A_POLY_BOW_Stand_Shoot_ToAiming_Neut"));
            Assert.That(shot.GetComponent<BowPresentation>().MoveClip.name, Is.EqualTo("RangeAttack1_Run"));
            Assert.That(shot.GetComponent<BowShot>().ArrowVisual.name, Is.EqualTo("Archer-Arrow"));
            Assert.That(
                System.Array.Exists(shot.GetComponent<BowPresentation>().LooseClip.events, entry => entry.functionName == "Shoot"),
                Is.True);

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
            var loadout = prefab.GetComponent<HeldPropLoadout>();
            Assert.That(loadout, Is.Not.Null);
            Assert.That(loadout.Pieces.Count, Is.EqualTo(1));
            AssertWieldable(loadout.Pieces[0].Prefab, WieldHands.Both, GripClass.Bow, HandSide.Left);
            Assert.That(loadout.Pieces[0].Prefab.name, Is.EqualTo("RiggedBow"));
            Assert.That(
                loadout.Pieces[0].Prefab.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh.vertexCount,
                Is.GreaterThan(50));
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
            }

            if (meshNames.Length > 1)
            {
                AssertWieldable(loadout.Pieces[0].Prefab, WieldHands.Right, GripClass.Sword, HandSide.Right);
                AssertWieldable(loadout.Pieces[1].Prefab, WieldHands.Left, GripClass.Shield, HandSide.Left);
            }
            else
            {
                AssertWieldable(loadout.Pieces[0].Prefab, WieldHands.Both, GripClass.Greatsword, HandSide.Right);
            }
        }

        private static void AssertWieldable(GameObject prefab, WieldHands hands, GripClass grip, HandSide mountHand)
        {
            var wieldable = prefab.GetComponent<Wieldable>();
            Assert.That(wieldable, Is.Not.Null, prefab.name);
            Assert.That(wieldable.Hands, Is.EqualTo(hands), prefab.name);
            Assert.That(wieldable.Grip, Is.EqualTo(grip), prefab.name);
            Assert.That(wieldable.MountHand, Is.EqualTo(mountHand), prefab.name);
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
