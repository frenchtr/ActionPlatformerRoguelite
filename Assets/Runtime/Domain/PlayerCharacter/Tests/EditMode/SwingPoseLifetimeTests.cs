using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapon;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class SwingPoseLifetimeTests
    {
        private GameObject player;
        private WeaponModule weapon;
        private CharacterAnimator animator;

        [SetUp]
        public void SetUp()
        {
            this.player = new GameObject(nameof(SwingPoseLifetimeTests));
            this.player.SetActive(false);
            this.weapon = this.player.AddComponent<WeaponModule>();
            WeaponCast.Populate(this.player);
            this.animator = this.player.AddComponent<CharacterAnimator>();
            this.player.SetActive(true);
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
        public void SwingPose_StaysThroughRecovery_AndDropsWhenTheCastEnds()
        {
            this.Attack(0.016f);
            Assert.That(this.weapon.IsAttacking, Is.True);
            Assert.That(this.animator.Apply(0.016f).IsSwinging, Is.True);

            this.Step(0.2f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));
            Assert.That(this.animator.Apply(0.016f).IsSwinging, Is.True);

            this.Step(1f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.animator.Apply(0.016f).IsSwinging, Is.False);
        }

        [Test]
        public void SwingPose_DropsTheFrameACancelEndsTheCast()
        {
            this.player.GetComponentInChildren<TimedWindup>(true).SetDuration(0.2f);
            this.Attack(0.016f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
            Assert.That(this.animator.Apply(0.016f).IsSwinging, Is.True);

            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                CancelWeaponCast = WeaponCastCancel.All,
                FacingSign = 1,
                DeltaTime = 0.016f,
            });

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.animator.Apply(0.016f).IsSwinging, Is.False);
        }

        [Test]
        public void BowDrawPose_DropsTheFrameTheDrawIsCancelled()
        {
            var bow = new GameObject("Bow");
            WeaponCast.ApplyBow(bow);
            this.weapon.Equip(bow);
            Object.DestroyImmediate(bow);

            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { BlockDown = true, BlockHeld = true },
                FacingSign = 1,
                DeltaTime = 0.016f,
            });
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { BlockHeld = true },
                FacingSign = 1,
                DeltaTime = 0.4f,
            });
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { BlockHeld = true, AttackDown = true, AttackHeld = true },
                FacingSign = 1,
                DeltaTime = 0.016f,
            });
            Assert.That(this.weapon.IsDrawing, Is.True);
            Assert.That(this.animator.Apply(0.016f).IsSwinging, Is.True);

            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                CancelWeaponCast = WeaponCastCancel.Startup,
                Command = new CharacterCommand { AttackHeld = true },
                FacingSign = 1,
                DeltaTime = 0.016f,
            });

            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(this.animator.Apply(0.016f).IsSwinging, Is.False);
            Assert.That(this.ArrowCount(), Is.EqualTo(0));
        }

        private void Attack(float deltaTime)
        {
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                Command = new CharacterCommand { AttackDown = true },
                FacingSign = 1,
                DeltaTime = deltaTime,
            });
        }

        private void Step(float deltaTime)
        {
            this.weapon.BeforeUpdate(new CharacterSimulationContext
            {
                FacingSign = 1,
                DeltaTime = deltaTime,
            });
        }

        private int ArrowCount()
        {
            return Object.FindObjectsByType<ArrowProjectile>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        }
    }
}
