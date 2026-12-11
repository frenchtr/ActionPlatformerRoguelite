using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class PlungeModuleTests
    {
        private GameObject player;
        private PlungeModule plunge;
        private WeaponModule weapon;
        private AdvanceModule dash;

        [SetUp]
        public void SetUp()
        {
            this.player = new GameObject(nameof(PlungeModuleTests));
            this.player.SetActive(false);
            this.plunge = this.player.AddComponent<PlungeModule>();
            this.dash = this.player.AddComponent<AdvanceModule>();
            this.weapon = this.player.AddComponent<WeaponModule>();
            var sword = new GameObject("Shortsword");
            WeaponCast.ApplyProfile(sword, WeaponProfile.Shortsword);
            this.player.SetActive(true);
            this.weapon.Equip(sword);
            Object.DestroyImmediate(sword);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.player != null)
            {
                Object.DestroyImmediate(this.player);
            }
        }

        [Test]
        public void AirAttack_Dives_AndDoesNotStartASwingOrDash()
        {
            var velocity = Vector3.zero;
            var context = this.Context(airborne: true, new CharacterCommand { AttackDown = true, AdvanceDown = true });
            this.plunge.BeforeUpdate(context);
            this.weapon.BeforeUpdate(context);
            this.plunge.ContributeVelocity(context, ref velocity);
            this.dash.ContributeVelocity(context, ref velocity);

            Assert.That(this.plunge.IsPlunging, Is.True);
            Assert.That(velocity.y, Is.EqualTo(-PlungeModule.DiveSpeed).Within(0.001f));
            Assert.That(velocity.x, Is.EqualTo(PlungeModule.ForwardSpeed).Within(0.001f));
            Assert.That(context.SuppressAttack, Is.True);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.dash.IsAdvancing, Is.False);
        }

        [Test]
        public void GroundedAttack_StaysASwing()
        {
            var context = this.Context(airborne: false, new CharacterCommand { AttackDown = true }, 0.016f);
            this.plunge.BeforeUpdate(context);
            this.weapon.BeforeUpdate(context);

            Assert.That(this.plunge.IsPlunging, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
        }

        [Test]
        public void Landing_HitsGroundedEnemies_ThenRecovers()
        {
            var enemy = new GameObject("Enemy");
            enemy.SetActive(false);
            var health = enemy.AddComponent<HealthBehaviour>();
            var capsule = enemy.AddComponent<CapsuleCollider>();
            capsule.height = 1.4f;
            capsule.radius = 0.4f;
            capsule.center = new Vector3(0f, 0.7f, 0f);
            var awake = typeof(HealthBehaviour).GetMethod(
                "Awake",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            awake.Invoke(health, null);
            enemy.SetActive(true);
            enemy.transform.position = new Vector3(0.9f, 0f, 0f);
            Physics.SyncTransforms();

            this.plunge.BeforeUpdate(this.Context(airborne: true, new CharacterCommand { AttackDown = true }));
            this.plunge.BeforeUpdate(this.Context(airborne: false, default));

            var expected = 100f - (WeaponProfile.Shortsword.Damage * PlungeModule.DamageMultiplier);
            Assert.That(health.Health.Current.Value, Is.EqualTo(expected).Within(0.001f));
            Assert.That(this.plunge.IsPlunging, Is.True);

            var recovery = this.Context(airborne: false, new CharacterCommand { AttackDown = true }, 0.016f);
            this.plunge.BeforeUpdate(recovery);
            this.weapon.BeforeUpdate(recovery);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));

            Object.DestroyImmediate(enemy);
        }

        [Test]
        public void Bow_DoesNotPlunge()
        {
            var bow = new GameObject("Bow");
            WeaponCast.ApplyBow(bow);
            this.weapon.Equip(bow);
            Object.DestroyImmediate(bow);

            var context = this.Context(airborne: true, new CharacterCommand { AttackDown = true, AttackHeld = true });
            this.plunge.BeforeUpdate(context);
            this.weapon.BeforeUpdate(context);

            Assert.That(this.plunge.IsPlunging, Is.False);
            Assert.That(this.weapon.IsDrawing, Is.True);
        }

        private CharacterSimulationContext Context(bool airborne, CharacterCommand command, float deltaTime = 0.05f)
        {
            return new CharacterSimulationContext
            {
                Command = command,
                FacingSign = 1,
                DeltaTime = deltaTime,
                Motor = new CharacterMotorSnapshot { IsStableOnGround = !airborne },
            };
        }
    }
}
