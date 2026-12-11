using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class BackstepAttackTests
    {
        private GameObject player;
        private BackstepModule backstep;
        private WeaponModule weapon;

        [SetUp]
        public void SetUp()
        {
            this.player = new GameObject(nameof(BackstepAttackTests));
            this.player.SetActive(false);
            this.player.AddComponent<HealthBehaviour>();
            this.backstep = this.player.AddComponent<BackstepModule>();
            this.weapon = this.player.AddComponent<WeaponModule>();
            var sword = new GameObject("Shortsword");
            WeaponCast.ApplyProfile(sword, WeaponProfile.Shortsword);
            Invoke(this.player.GetComponent<HealthBehaviour>(), "Awake");
            this.player.SetActive(true);
            this.weapon.Equip(sword);
            Object.DestroyImmediate(sword);
            this.StartHop();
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
        public void AttackDuringTheHop_LungesForwardAndSwings()
        {
            var context = this.Context(new CharacterCommand { AttackDown = true }, 0.016f);
            this.backstep.BeforeUpdate(context);
            this.weapon.BeforeUpdate(context);
            var velocity = Vector3.zero;
            this.backstep.ContributeVelocity(context, ref velocity);

            Assert.That(this.backstep.IsBackstepping, Is.False);
            Assert.That(this.backstep.IsFollowUp, Is.True);
            Assert.That(velocity.x, Is.EqualTo(BackstepModule.LungeSpeed).Within(0.001f));
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
        }

        [Test]
        public void AttackJustAfterTheHop_StillLunges()
        {
            this.backstep.AfterUpdate(this.Context(default, 1f));
            Assert.That(this.backstep.IsBackstepping, Is.False);

            var context = this.Context(new CharacterCommand { AttackDown = true }, 0.016f);
            this.backstep.BeforeUpdate(context);
            var velocity = Vector3.zero;
            this.backstep.ContributeVelocity(context, ref velocity);

            Assert.That(this.backstep.IsFollowUp, Is.True);
            Assert.That(velocity.x, Is.EqualTo(BackstepModule.LungeSpeed).Within(0.001f));
        }

        [Test]
        public void AttackAfterTheWindow_DoesNotLunge()
        {
            this.backstep.AfterUpdate(this.Context(default, 1f));
            this.backstep.BeforeUpdate(this.Context(default, BackstepModule.FollowUpWindow + 0.05f));

            var context = this.Context(new CharacterCommand { AttackDown = true }, 0.016f);
            this.backstep.BeforeUpdate(context);
            var velocity = Vector3.zero;
            this.backstep.ContributeVelocity(context, ref velocity);

            Assert.That(this.backstep.IsFollowUp, Is.False);
            Assert.That(velocity.x, Is.EqualTo(0f).Within(0.001f));
        }

        private void StartHop()
        {
            var velocity = Vector3.zero;
            this.backstep.ContributeVelocity(this.Context(new CharacterCommand { BackstepDown = true }, 0.016f), ref velocity);
            Assert.That(this.backstep.IsBackstepping, Is.True);
        }

        private CharacterSimulationContext Context(CharacterCommand command, float deltaTime)
        {
            return new CharacterSimulationContext
            {
                Command = command,
                FacingSign = 1,
                DeltaTime = deltaTime,
                Motor = new CharacterMotorSnapshot { IsStableOnGround = true },
            };
        }

        private static void Invoke(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            method.Invoke(target, null);
        }
    }
}
