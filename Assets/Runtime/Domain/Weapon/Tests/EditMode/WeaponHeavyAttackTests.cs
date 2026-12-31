using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapon;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Weapon
{
    public class WeaponHeavyAttackTests
    {
        private GameObject player;
        private GameObject enemy;
        private WeaponModule weapon;
        private HealthBehaviour enemyHealth;

        [SetUp]
        public void SetUp()
        {
            this.player = new GameObject(nameof(WeaponHeavyAttackTests));
            this.player.SetActive(false);
            this.weapon = this.player.AddComponent<WeaponModule>();
            var sword = new GameObject("Shortsword");
            WeaponCast.ApplyProfile(sword, WeaponProfile.Shortsword);
            this.weapon.Equip(sword);
            Object.DestroyImmediate(sword);

            this.enemy = new GameObject("HeavyTarget");
            this.enemy.SetActive(false);
            var capsule = this.enemy.AddComponent<CapsuleCollider>();
            capsule.radius = 0.35f;
            capsule.height = 1.4f;
            capsule.center = new Vector3(0f, 0.7f, 0f);
            this.enemyHealth = this.enemy.AddComponent<HealthBehaviour>();
            InvokeMessage(this.enemyHealth, "Awake");
            this.enemy.SetActive(true);
            this.enemy.transform.position = new Vector3(1.2f, 0f, 0f);
            Physics.SyncTransforms();

            this.player.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.player != null)
            {
                Object.DestroyImmediate(this.player);
            }

            if (this.enemy != null)
            {
                Object.DestroyImmediate(this.enemy);
            }
        }

        [Test]
        public void Tap_StartsTheLightWindup_AndDealsLightDamage()
        {
            this.Tick(new CharacterCommand { AttackDown = true }, 0.016f);

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
            Assert.That(this.Windup.Duration, Is.EqualTo(WeaponProfile.Shortsword.WindupDuration).Within(0.001f));

            this.FinishCast();

            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(100f - WeaponProfile.Shortsword.Damage).Within(0.001f));
            Assert.That(this.Damage.HeavyDamageBonus, Is.EqualTo(0f));
        }

        [Test]
        public void ReleaseBeforeTheHold_StartsTheLightSwing()
        {
            this.Tick(new CharacterCommand { AttackDown = true, AttackHeld = true }, 0.05f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));

            this.Tick(new CharacterCommand { AttackReleased = true }, 0.016f);

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
            Assert.That(this.Windup.Duration, Is.EqualTo(WeaponProfile.Shortsword.WindupDuration).Within(0.001f));
            Assert.That(this.Damage.HeavyDamageBonus, Is.EqualTo(0f));
        }

        [Test]
        public void HoldAcrossTheThreshold_UsesTheHeavyWindup_AndTheDamageBonus()
        {
            this.weapon.AddDamageBonus(10f);
            this.HoldUntilHeavy();

            var profile = WeaponProfile.Shortsword;
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
            Assert.That(this.Windup.Duration, Is.EqualTo(profile.HeavyWindupDuration).Within(0.001f));
            Assert.That(this.Window.Duration, Is.EqualTo(profile.HeavyActiveDuration).Within(0.001f));
            Assert.That(this.Damage.HeavyDamageBonus, Is.EqualTo(profile.HeavyDamage - profile.Damage).Within(0.001f));

            this.FinishCast();

            var expected = 100f - (profile.Damage + 10f + (profile.HeavyDamage - profile.Damage));
            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(expected).Within(0.001f));
        }

        [Test]
        public void HeavyRecovery_RestoresTheRelicShortenedLightSwing()
        {
            this.weapon.ReduceRecoveryDuration(0.04f);
            var lightRecovery = WeaponProfile.Shortsword.RecoveryDuration - 0.04f;
            this.HoldUntilHeavy();

            var heavyRecovery = WeaponProfile.Shortsword.HeavyRecoveryDuration - 0.04f;
            Assert.That(this.Recovery.Duration, Is.EqualTo(heavyRecovery).Within(0.001f));

            this.FinishCast();

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.Recovery.Duration, Is.EqualTo(lightRecovery).Within(0.001f));
            Assert.That(this.Windup.Duration, Is.EqualTo(WeaponProfile.Shortsword.WindupDuration).Within(0.001f));
            Assert.That(this.Damage.HeavyDamageBonus, Is.EqualTo(0f));

            this.Tick(new CharacterCommand { AttackDown = true }, 0.016f);

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
            Assert.That(this.Windup.Duration, Is.EqualTo(WeaponProfile.Shortsword.WindupDuration).Within(0.001f));
            Assert.That(this.Recovery.Duration, Is.EqualTo(lightRecovery).Within(0.001f));
        }

        [Test]
        public void HoldingThroughASwing_DoesNotQueueAnother()
        {
            this.Tick(new CharacterCommand { AttackDown = true }, 0.016f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));

            this.Tick(new CharacterCommand { AttackHeld = true }, 0.5f);
            Assert.That(this.Windup.Duration, Is.EqualTo(WeaponProfile.Shortsword.WindupDuration).Within(0.001f));
            Assert.That(this.weapon.ActiveAbility.State, Is.Not.EqualTo(AbilityState.Idle));

            this.FinishCast();
            this.Tick(new CharacterCommand { AttackHeld = true }, 0.5f);

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.Windup.Duration, Is.EqualTo(WeaponProfile.Shortsword.WindupDuration).Within(0.001f));
        }

        [Test]
        public void SuppressedPress_DoesNotStartAHeavy_WhileTheButtonStaysDown()
        {
            this.Tick(
                new CharacterCommand { AttackDown = true, AttackHeld = true },
                0.5f,
                suppressAttack: true);

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.Windup.Duration, Is.EqualTo(WeaponProfile.Shortsword.WindupDuration).Within(0.001f));

            this.Tick(new CharacterCommand { AttackHeld = true }, 0.5f);

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.Damage.HeavyDamageBonus, Is.EqualTo(0f));
        }

        [Test]
        public void HoldThatVanishesWithoutARelease_CancelsThePendingSwing()
        {
            this.Tick(new CharacterCommand { AttackDown = true, AttackHeld = true }, 0.05f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));

            this.Tick(default, 0.05f);

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.Windup.Duration, Is.EqualTo(WeaponProfile.Shortsword.WindupDuration).Within(0.001f));

            this.Tick(new CharacterCommand { AttackDown = true }, 0.016f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
        }

        [Test]
        public void CancelledHold_DoesNotStartTheLightSwing()
        {
            this.Tick(new CharacterCommand { AttackDown = true, AttackHeld = true }, 0.05f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));

            this.Tick(new CharacterCommand { AttackCancelled = true }, 0.016f);

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.Windup.Duration, Is.EqualTo(WeaponProfile.Shortsword.WindupDuration).Within(0.001f));
        }

        [Test]
        public void WeaponWithoutAHeavy_FiresOnThePress_WhileTheButtonStaysDown()
        {
            var template = new GameObject("Press");
            WeaponCast.ApplyProfile(template, WeaponProfile.Shortsword);
            Object.DestroyImmediate(template.GetComponentInChildren<HeavySwing>(true));
            this.weapon.Equip(template);
            Object.DestroyImmediate(template);

            this.Tick(new CharacterCommand { AttackDown = true, AttackHeld = true }, 0.016f);

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
            Assert.That(this.Windup.Duration, Is.EqualTo(WeaponProfile.Shortsword.WindupDuration).Within(0.001f));
            Assert.That(this.Damage.HeavyDamageBonus, Is.EqualTo(0f));
        }

        [Test]
        public void Bow_HoldPastTheSwingThreshold_LoosesOnRelease()
        {
            var template = new GameObject("Bow");
            WeaponCast.ApplyBow(template);
            this.weapon.Equip(template);
            Object.DestroyImmediate(template);

            Assert.That(this.player.GetComponentInChildren<HeavySwing>(true), Is.Null);
            foreach (var leftover in Object.FindObjectsByType<ArrowProjectile>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(leftover.gameObject);
            }

            this.Tick(new CharacterCommand { AttackDown = true, AttackHeld = true }, 0.05f);
            this.Tick(new CharacterCommand { AttackHeld = true }, 0.2f);

            Assert.That(this.weapon.UsesBow, Is.True);
            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(
                Object.FindObjectsByType<ArrowProjectile>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length,
                Is.EqualTo(0));

            this.Tick(new CharacterCommand { BlockDown = true, BlockHeld = true }, 0f);
            this.Tick(new CharacterCommand { BlockHeld = true }, 0.3f);
            this.Tick(new CharacterCommand { BlockHeld = true, AttackDown = true, AttackHeld = true }, 0f);
            this.Tick(new CharacterCommand { BlockHeld = true, AttackHeld = true }, 0.75f);

            Assert.That(this.weapon.IsDrawing, Is.True);
            Assert.That(this.weapon.DrawCharge, Is.EqualTo(1f).Within(0.001f));
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));

            this.Tick(new CharacterCommand { BlockHeld = true, AttackReleased = true }, 0.016f);

            Assert.That(this.weapon.IsDrawing, Is.False);
            var arrows = Object.FindObjectsByType<ArrowProjectile>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(arrows.Length, Is.EqualTo(1));
            Assert.That(arrows[0].Pierces, Is.True);
            Object.DestroyImmediate(arrows[0].gameObject);
        }

        [Test]
        public void Equip_StampsHeavySwing_ForGreatswordAndShortsword()
        {
            var greatsword = new GameObject("Greatsword");
            WeaponCast.ApplyProfile(greatsword, WeaponProfile.Greatsword);
            var shortsword = new GameObject("Shortsword");
            WeaponCast.ApplyProfile(shortsword, WeaponProfile.Shortsword);

            this.weapon.Equip(greatsword);
            this.AssertHeavy(WeaponProfile.Greatsword);

            this.weapon.Equip(shortsword);
            this.AssertHeavy(WeaponProfile.Shortsword);
            Assert.That(this.Windup.Duration, Is.EqualTo(WeaponProfile.Shortsword.WindupDuration).Within(0.001f));

            Object.DestroyImmediate(greatsword);
            Object.DestroyImmediate(shortsword);
        }

        private void HoldUntilHeavy()
        {
            this.Tick(new CharacterCommand { AttackDown = true, AttackHeld = true }, 0.1f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            this.Tick(new CharacterCommand { AttackHeld = true }, 0.1f);
        }

        private void FinishCast()
        {
            for (var i = 0; i < 8 && this.weapon.ActiveAbility.State != AbilityState.Idle; i++)
            {
                this.Tick(default, 1f);
            }
        }

        private void Tick(CharacterCommand command, float deltaTime, bool suppressAttack = false)
        {
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = command,
                FacingSign = 1,
                DeltaTime = deltaTime,
                SuppressAttack = suppressAttack,
            });
        }

        private void AssertHeavy(WeaponProfile profile)
        {
            var heavy = this.player.GetComponentInChildren<HeavySwing>(true);
            Assert.That(heavy, Is.Not.Null);
            Assert.That(heavy.WindupDuration, Is.EqualTo(profile.HeavyWindupDuration).Within(0.001f));
            Assert.That(heavy.ActiveDuration, Is.EqualTo(profile.HeavyActiveDuration).Within(0.001f));
            Assert.That(heavy.RecoveryDuration, Is.EqualTo(profile.HeavyRecoveryDuration).Within(0.001f));
            Assert.That(heavy.Damage, Is.EqualTo(profile.HeavyDamage).Within(0.001f));
            Assert.That(heavy.ForwardOffset, Is.EqualTo(profile.HeavyForwardOffset).Within(0.001f));
            Assert.That(heavy.ImpactShake, Is.EqualTo(profile.HeavyImpactShake).Within(0.001f));
            Assert.That(heavy.HitboxSize, Is.EqualTo(profile.HeavyHitboxSize));
        }

        private TimedWindup Windup => this.player.GetComponentInChildren<TimedWindup>(true);

        private TimedRecovery Recovery => this.player.GetComponentInChildren<TimedRecovery>(true);

        private ActiveWindowDelivery Window => this.player.GetComponentInChildren<ActiveWindowDelivery>(true);

        private SwingDamageEffect Damage => this.player.GetComponentInChildren<SwingDamageEffect>(true);

        private static void InvokeMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }
    }
}
