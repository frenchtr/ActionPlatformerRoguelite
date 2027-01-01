using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Weapons
{
    public class WeaponModuleStartingProfileTests
    {
        [Test]
        public void Equip_SwapsPrefab_AndResetRestoresThatWeaponIncludingWindup()
        {
            var player = new GameObject(nameof(Equip_SwapsPrefab_AndResetRestoresThatWeaponIncludingWindup));
            player.SetActive(false);
            var weapon = player.AddComponent<WeaponModule>();
            var shortsword = Build("Shortsword", WeaponProfile.Shortsword);
            var cleaver = Build("Cleaver", WeaponProfile.Cleaver);
            player.SetActive(true);

            weapon.Equip(cleaver.Root);

            var cleaverProfile = WeaponProfile.Cleaver;
            var stat = player.GetComponent<PlayerStatGraphBehaviour>().Graph.AttackPowerStat;
            Assert.That(stat.Base, Is.EqualTo(cleaverProfile.Damage).Within(0.001f));
            Assert.That(Swing<SwingDamageEffect>(player).Damage, Is.EqualTo(cleaverProfile.Damage).Within(0.001f));
            Assert.That(Swing<TimedWindup>(player).Duration, Is.EqualTo(cleaverProfile.WindupDuration).Within(0.001f));
            Assert.That(Swing<ActiveWindowDelivery>(player).Duration, Is.EqualTo(cleaverProfile.ActiveDuration).Within(0.001f));
            Assert.That(Swing<TimedRecovery>(player).Duration, Is.EqualTo(cleaverProfile.RecoveryDuration).Within(0.001f));
            Assert.That(Swing<ForwardBoxResolver>(player).ForwardOffset, Is.EqualTo(cleaverProfile.ForwardOffset).Within(0.001f));
            Assert.That(Swing<ForwardBoxResolver>(player).HitboxSize.x, Is.EqualTo(cleaverProfile.HitboxSize.x).Within(0.001f));
            Assert.That(Swing<ImpactShakeEffect>(player).Force, Is.EqualTo(cleaverProfile.ImpactShake).Within(0.001f));
            Assert.That(Swing<SwingDamageEffect>(player).RiposteMultiplier, Is.EqualTo(cleaverProfile.RiposteMultiplier).Within(0.001f));
            Assert.That(player.transform.Find("Weapons").childCount, Is.EqualTo(1));
            Assert.That(
                weapon.ActiveAbility.OwnerOverride,
                Is.SameAs(player.transform.Find("Weapons").GetChild(0).gameObject));

            stat.AddModifier(new StatModifier(
                new PriorityModifierGroup(0),
                ModifierStackingMode.Additive,
                5f,
                player));
            weapon.ReduceRecoveryDuration(0.1f);
            Swing<TimedWindup>(player).SetDuration(0.01f);

            weapon.Reset();

            Assert.That(stat.Base, Is.EqualTo(cleaverProfile.Damage).Within(0.001f));
            Assert.That(stat.Modifiers.Count, Is.EqualTo(0));
            Assert.That(Swing<TimedWindup>(player).Duration, Is.EqualTo(cleaverProfile.WindupDuration).Within(0.001f));
            Assert.That(Swing<TimedRecovery>(player).Duration, Is.EqualTo(cleaverProfile.RecoveryDuration).Within(0.001f));
            Assert.That(Swing<ImpactShakeEffect>(player).Force, Is.EqualTo(cleaverProfile.ImpactShake).Within(0.001f));
            Assert.That(weapon.IsEvolved, Is.False);

            weapon.Equip(shortsword.Root);

            var shortswordProfile = WeaponProfile.Shortsword;
            Assert.That(stat.Base, Is.EqualTo(shortswordProfile.Damage).Within(0.001f));
            Assert.That(weapon.Damage.Base, Is.EqualTo(shortswordProfile.Damage).Within(0.001f));
            Assert.That(Swing<TimedWindup>(player).Duration, Is.EqualTo(shortswordProfile.WindupDuration).Within(0.001f));
            Assert.That(Swing<TimedRecovery>(player).Duration, Is.EqualTo(shortswordProfile.RecoveryDuration).Within(0.001f));
            Assert.That(player.transform.Find("Weapons").childCount, Is.EqualTo(1));
            Assert.That(player.transform.Find("Weapons").GetChild(0).name, Is.EqualTo("Shortsword"));

            Object.DestroyImmediate(player);
            shortsword.Destroy();
            cleaver.Destroy();
        }

        [Test]
        public void Equip_PushesDefenseBaselines_AndResetTuningRestoresTheEquippedWeapon()
        {
            var player = new GameObject(nameof(Equip_PushesDefenseBaselines_AndResetTuningRestoresTheEquippedWeapon));
            player.SetActive(false);
            var weapon = player.AddComponent<WeaponModule>();
            var parry = player.AddComponent<ParryModule>();
            var block = player.AddComponent<BlockModule>();
            var shortsword = Build("Shortsword", WeaponProfile.Shortsword);
            var cleaver = Build("Cleaver", WeaponProfile.Cleaver);
            player.SetActive(true);

            weapon.Equip(cleaver.Root);
            Assert.That(parry.ParryRange, Is.EqualTo(WeaponProfile.Cleaver.ParryRange).Within(0.001f));
            Assert.That(block.ChipDamageFraction, Is.EqualTo(WeaponProfile.Cleaver.ChipDamageFraction).Within(0.001f));

            parry.ParryRange = 9f;
            block.ChipDamageFraction = 0.05f;
            parry.ResetTuning();
            block.ResetTuning();
            Assert.That(parry.ParryRange, Is.EqualTo(WeaponProfile.Cleaver.ParryRange).Within(0.001f));
            Assert.That(block.ChipDamageFraction, Is.EqualTo(WeaponProfile.Cleaver.ChipDamageFraction).Within(0.001f));

            weapon.Equip(shortsword.Root);
            Assert.That(parry.ParryRange, Is.EqualTo(WeaponProfile.Shortsword.ParryRange).Within(0.001f));
            Assert.That(block.ChipDamageFraction, Is.EqualTo(WeaponProfile.Shortsword.ChipDamageFraction).Within(0.001f));

            parry.ParryRange = 1f;
            block.ChipDamageFraction = 0.1f;
            parry.ResetTuning();
            block.ResetTuning();
            Assert.That(parry.ParryRange, Is.EqualTo(WeaponProfile.Shortsword.ParryRange).Within(0.001f));
            Assert.That(block.ChipDamageFraction, Is.EqualTo(WeaponProfile.Shortsword.ChipDamageFraction).Within(0.001f));

            Object.DestroyImmediate(player);
            shortsword.Destroy();
            cleaver.Destroy();
        }

        private static T Swing<T>(GameObject player) where T : Component
        {
            return player.GetComponentInChildren<T>(true);
        }

        private static BuiltWeapon Build(string name, WeaponProfile profile)
        {
            var root = new GameObject(name);
            WeaponCast.ApplyProfile(root, profile);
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
