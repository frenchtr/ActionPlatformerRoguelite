using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Weapon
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

            var stat = weapon.Damage as Stat;
            Assert.That(stat.Base, Is.EqualTo(36f).Within(0.001f));
            Assert.That(Swing<SwingDamageEffect>(player).Damage, Is.EqualTo(36f).Within(0.001f));
            Assert.That(Swing<TimedWindup>(player).Duration, Is.EqualTo(0.24f).Within(0.001f));
            Assert.That(Swing<ActiveWindowDelivery>(player).Duration, Is.EqualTo(0.2f).Within(0.001f));
            Assert.That(Swing<TimedRecovery>(player).Duration, Is.EqualTo(0.58f).Within(0.001f));
            Assert.That(Swing<ForwardBoxResolver>(player).ForwardOffset, Is.EqualTo(2.2f).Within(0.001f));
            Assert.That(Swing<ForwardBoxResolver>(player).HitboxSize.x, Is.EqualTo(3.6f).Within(0.001f));
            Assert.That(Swing<ImpactShakeEffect>(player).Force, Is.EqualTo(0.85f).Within(0.001f));
            Assert.That(Swing<SwingDamageEffect>(player).RiposteMultiplier, Is.EqualTo(1.5f).Within(0.001f));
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

            Assert.That(stat.Base, Is.EqualTo(36f).Within(0.001f));
            Assert.That(stat.Modifiers.Count, Is.EqualTo(0));
            Assert.That(Swing<TimedWindup>(player).Duration, Is.EqualTo(0.24f).Within(0.001f));
            Assert.That(Swing<TimedRecovery>(player).Duration, Is.EqualTo(0.58f).Within(0.001f));
            Assert.That(Swing<ImpactShakeEffect>(player).Force, Is.EqualTo(0.85f).Within(0.001f));
            Assert.That(weapon.IsEvolved, Is.False);

            weapon.Equip(shortsword.Root);

            Assert.That((weapon.Damage as Stat).Base, Is.EqualTo(14f).Within(0.001f));
            Assert.That(Swing<TimedWindup>(player).Duration, Is.EqualTo(0.08f).Within(0.001f));
            Assert.That(Swing<TimedRecovery>(player).Duration, Is.EqualTo(0.23f).Within(0.001f));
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
            Assert.That(parry.ParryRange, Is.EqualTo(2.4f).Within(0.001f));
            Assert.That(block.ChipDamageFraction, Is.EqualTo(0.3f).Within(0.001f));

            parry.ParryRange = 9f;
            block.ChipDamageFraction = 0.05f;
            parry.ResetTuning();
            block.ResetTuning();
            Assert.That(parry.ParryRange, Is.EqualTo(2.4f).Within(0.001f));
            Assert.That(block.ChipDamageFraction, Is.EqualTo(0.3f).Within(0.001f));

            weapon.Equip(shortsword.Root);
            Assert.That(parry.ParryRange, Is.EqualTo(3.6f).Within(0.001f));
            Assert.That(block.ChipDamageFraction, Is.EqualTo(0.65f).Within(0.001f));

            parry.ParryRange = 1f;
            block.ChipDamageFraction = 0.1f;
            parry.ResetTuning();
            block.ResetTuning();
            Assert.That(parry.ParryRange, Is.EqualTo(3.6f).Within(0.001f));
            Assert.That(block.ChipDamageFraction, Is.EqualTo(0.65f).Within(0.001f));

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
