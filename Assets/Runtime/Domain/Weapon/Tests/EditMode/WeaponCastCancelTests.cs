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
    public class WeaponCastCancelTests
    {
        private GameObject player;
        private GameObject enemy;
        private WeaponModule weapon;
        private DashModule dash;
        private BackstepModule backstep;
        private JumpModule jump;
        private HealthBehaviour enemyHealth;

        [SetUp]
        public void SetUp()
        {
            this.player = new GameObject(nameof(WeaponCastCancelTests));
            this.player.SetActive(false);
            this.weapon = this.player.AddComponent<WeaponModule>();
            this.dash = this.player.AddComponent<DashModule>();
            this.backstep = this.player.AddComponent<BackstepModule>();
            this.jump = this.player.AddComponent<JumpModule>();
            this.player.AddComponent<BlockModule>();
            WeaponCast.Populate(this.player);
            this.player.SetActive(true);

            this.enemy = new GameObject("CancelTarget");
            this.enemy.SetActive(false);
            var capsule = this.enemy.AddComponent<CapsuleCollider>();
            capsule.radius = 0.35f;
            capsule.height = 1.4f;
            capsule.center = new Vector3(0f, 0.7f, 0f);
            this.enemyHealth = this.enemy.AddComponent<HealthBehaviour>();
            InvokeMessage(this.enemyHealth, "Awake");
            this.enemy.SetActive(true);
            this.PlaceEnemy(1.5f);
        }

        [TearDown]
        public void TearDown()
        {
            var arrows = Object.FindObjectsByType<ArrowProjectile>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (var i = 0; i < arrows.Length; i++)
            {
                if (arrows[i] != null)
                {
                    Object.DestroyImmediate(arrows[i].gameObject);
                }
            }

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
        public void Dash_DuringWindup_EndsTheCastBeforeTheHit()
        {
            this.Windup(0.05f);
            this.Attack(0.04f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));

            this.Simulate(new CharacterCommand { DashDown = true }, 0.016f);

            Assert.That(this.dash.IsDashing, Is.True);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.Window.IsActive, Is.False);
            Assert.That(this.enemyHealth.Health.Current.Value, Is.EqualTo(100f));
        }

        [Test]
        public void Dash_DuringActive_SpendsTheHitWindowTheSameFrame()
        {
            this.Windup(0f);
            this.Attack(0.016f);
            Assert.That(this.weapon.IsAttacking, Is.True);
            Assert.That(this.Window.IsActive, Is.True);

            this.Simulate(new CharacterCommand { DashDown = true }, 0.016f);

            Assert.That(this.dash.IsDashing, Is.True);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.Window.IsActive, Is.False);
        }

        [Test]
        public void Dash_DuringRecovery_ReturnsToIdleTheSameFrame()
        {
            this.EnterRecovery();

            this.Simulate(new CharacterCommand { DashDown = true }, 0.016f);

            Assert.That(this.dash.IsDashing, Is.True);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
        }

        [Test]
        public void Backstep_DuringActive_SpendsTheHitWindowTheSameFrame()
        {
            this.Windup(0f);
            this.Attack(0.016f);

            this.Simulate(new CharacterCommand { BackstepDown = true }, 0.016f);

            Assert.That(this.backstep.IsBackstepping, Is.True);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.Window.IsActive, Is.False);
        }

        [Test]
        public void Dash_OnCooldown_DoesNotCancel()
        {
            this.Simulate(new CharacterCommand { DashDown = true }, 0.016f);
            this.Simulate(default, 0.2f);
            Assert.That(this.dash.IsDashing, Is.False);

            this.Windup(0.5f);
            this.Attack(0.016f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));

            this.Simulate(new CharacterCommand { DashDown = true }, 0.016f);

            Assert.That(this.dash.IsDashing, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
        }

        [Test]
        public void Jump_CancelsWindupAndRecovery_AndLeavesTheActiveWindow()
        {
            this.Windup(0.2f);
            this.Attack(0.016f);
            this.Simulate(new CharacterCommand { JumpDown = true }, 0.016f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));

            this.ReadyJump();
            this.Windup(0f);
            this.Attack(0.016f);
            Assert.That(this.Window.IsActive, Is.True);
            this.Simulate(new CharacterCommand { JumpDown = true }, 0.016f);
            Assert.That(this.weapon.IsAttacking, Is.True);
            Assert.That(this.Window.IsActive, Is.True);

            this.ReadyJump();
            this.Step(0.2f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));
            this.Simulate(new CharacterCommand { JumpDown = true }, 0.016f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
        }

        [Test]
        public void Block_CancelsWindupAndRecovery_AndLeavesTheActiveWindow()
        {
            this.Windup(0.2f);
            this.Attack(0.016f);
            this.Simulate(BlockPress(), 0.016f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));

            this.Windup(0f);
            this.Attack(0.016f);
            this.Simulate(BlockPress(), 0.016f);
            Assert.That(this.weapon.IsAttacking, Is.True);
            Assert.That(this.Window.IsActive, Is.True);

            this.Step(0.2f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));
            this.Simulate(BlockPress(), 0.016f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
        }

        [Test]
        public void Jump_ThatCannotHappen_LeavesTheCast()
        {
            this.jump.MaxAirJumps = 0;
            this.Simulate(default, 0.25f, grounded: false);
            this.Windup(0.4f);
            this.Attack(0.016f);

            this.Simulate(new CharacterCommand { JumpDown = true }, 0.016f, grounded: false);

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
        }

        [Test]
        public void AttackDuringActive_DoesNotSkipTheHit_AndBuffersThroughRecovery()
        {
            this.Windup(0f);
            this.Attack(0.016f);
            this.Attack(0.016f);

            Assert.That(this.weapon.IsAttacking, Is.True);
            Assert.That(this.Window.IsActive, Is.True);

            this.Step(0.2f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));

            this.Step(0.3f);
            Assert.That(this.weapon.IsAttacking, Is.True);
        }

        [Test]
        public void BufferedPress_FiresOnTheFirstIdleFrameAfterDash()
        {
            this.EnterRecovery();
            this.Attack(0.016f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));

            this.Simulate(new CharacterCommand { DashDown = true }, 0.016f);
            Assert.That(this.dash.IsDashing, Is.True);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.weapon.IsAttacking, Is.False);

            this.Simulate(default, 0.2f);
            Assert.That(this.dash.IsDashing, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));

            this.Simulate(default, 0.016f);
            Assert.That(this.weapon.IsAttacking, Is.True);
        }

        [Test]
        public void BufferedPress_FiresOnTheFirstIdleFrameAfterBackstep()
        {
            this.EnterRecovery();
            this.Attack(0.016f);

            this.Simulate(new CharacterCommand { BackstepDown = true }, 0.016f);
            Assert.That(this.backstep.IsBackstepping, Is.True);
            Assert.That(this.weapon.IsAttacking, Is.False);

            this.Simulate(default, 0.2f);
            Assert.That(this.backstep.IsBackstepping, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));

            this.Simulate(default, 0.016f);
            Assert.That(this.weapon.IsAttacking, Is.True);
        }

        [Test]
        public void DashAndAttack_OnTheSameFrame_DoNotStartANewSwing()
        {
            this.EnterRecovery();

            this.Simulate(new CharacterCommand { DashDown = true, AttackDown = true }, 0.016f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));

            this.Simulate(default, 0.2f);
            this.Simulate(default, 0.016f);

            Assert.That(this.dash.IsDashing, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
        }

        [Test]
        public void JumpAndAttack_OnTheSameFrame_DoNotStartANewSwing()
        {
            this.EnterRecovery();

            this.Simulate(new CharacterCommand { JumpDown = true, AttackDown = true }, 0.016f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));

            this.Step(0.016f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
        }

        [Test]
        public void Dash_DropsAHeldBowDraw_WithoutLoosing()
        {
            this.AssertDrawCancel(new CharacterCommand { DashDown = true });
            Assert.That(this.dash.IsDashing, Is.True);
        }

        [Test]
        public void Backstep_DropsAHeldBowDraw_WithoutLoosing()
        {
            this.AssertDrawCancel(new CharacterCommand { BackstepDown = true });
            Assert.That(this.backstep.IsBackstepping, Is.True);
        }

        [Test]
        public void Jump_DropsAHeldBowDraw_WithoutLoosing()
        {
            this.AssertDrawCancel(new CharacterCommand { JumpDown = true });
        }

        [Test]
        public void Block_DropsAHeldBowDraw_WithoutLoosing()
        {
            this.AssertDrawCancel(BlockPress());
        }

        [Test]
        public void Dash_CancelsBowRecovery()
        {
            this.EquipBow();
            this.LooseArrow();
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));
            Assert.That(this.ArrowCount(), Is.EqualTo(1));

            this.Simulate(new CharacterCommand { DashDown = true }, 0.016f);

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.ArrowCount(), Is.EqualTo(1));
        }

        [Test]
        public void Jump_CancelsBowRecovery()
        {
            this.EquipBow();
            this.LooseArrow();
            Assert.That(this.ArrowCount(), Is.EqualTo(1));

            this.Simulate(new CharacterCommand { JumpDown = true }, 0.016f);

            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.ArrowCount(), Is.EqualTo(1));
        }

        private void AssertDrawCancel(CharacterCommand command)
        {
            this.EquipBow();
            this.RaiseBow();
            this.weapon.BeforeUpdate(this.Command(
                new CharacterCommand { BlockHeld = true, AttackDown = true, AttackHeld = true },
                0.016f));
            Assert.That(this.weapon.IsDrawing, Is.True);

            command.AttackHeld = true;
            command.BlockHeld = true;
            this.Simulate(command, 0.016f);

            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));
            Assert.That(this.ArrowCount(), Is.EqualTo(0));

            this.weapon.BeforeUpdate(this.Command(
                new CharacterCommand { BlockHeld = true, AttackHeld = true },
                0.016f));
            Assert.That(this.weapon.IsDrawing, Is.False);
            Assert.That(this.ArrowCount(), Is.EqualTo(0));
        }

        private void RaiseBow()
        {
            this.weapon.BeforeUpdate(this.Command(new CharacterCommand { BlockDown = true, BlockHeld = true }, 0.016f));
            this.weapon.BeforeUpdate(this.Command(
                new CharacterCommand { BlockHeld = true },
                (this.weapon.MaxDrawSeconds * CharacterAnimationPose.BowPullShare) + 0.05f));
        }

        private void LooseArrow()
        {
            this.RaiseBow();
            this.weapon.BeforeUpdate(this.Command(
                new CharacterCommand { BlockHeld = true, AttackDown = true, AttackHeld = true },
                0.016f));
            this.weapon.BeforeUpdate(this.Command(
                new CharacterCommand { BlockHeld = true, AttackReleased = true },
                0.016f));
        }

        private void EquipBow()
        {
            var bow = new GameObject("Bow");
            WeaponCast.ApplyBow(bow);
            this.weapon.Equip(bow);
            Object.DestroyImmediate(bow);
        }

        private void EnterRecovery()
        {
            this.Windup(0f);
            this.Attack(0.2f);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Recovery));
        }

        private void Windup(float duration)
        {
            this.player.GetComponentInChildren<TimedWindup>(true).SetDuration(duration);
        }

        private ActiveWindowDelivery Window => this.player.GetComponentInChildren<ActiveWindowDelivery>(true);

        private void Attack(float deltaTime)
        {
            this.weapon.BeforeUpdate(this.Command(new CharacterCommand { AttackDown = true }, deltaTime));
        }

        private void Step(float deltaTime)
        {
            this.weapon.BeforeUpdate(this.Command(default, deltaTime));
        }

        private void ReadyJump()
        {
            this.Simulate(default, 0.016f);
        }

        private void Simulate(CharacterCommand command, float deltaTime, bool grounded = true)
        {
            var context = new CharacterSimulationContext
            {
                Command = command,
                Motor = new CharacterMotorSnapshot { IsStableOnGround = grounded },
                FacingSign = 1,
                DeltaTime = deltaTime,
            };
            var velocity = Vector3.zero;
            CharacterMovementController.Simulate(
                context,
                this.player.GetComponents<CharacterModule>(),
                Vector3.zero,
                ref velocity);
        }

        private CharacterSimulationContext Command(CharacterCommand command, float deltaTime)
        {
            return new CharacterSimulationContext
            {
                Command = command,
                Motor = new CharacterMotorSnapshot { IsStableOnGround = true },
                FacingSign = 1,
                DeltaTime = deltaTime,
            };
        }

        private static CharacterCommand BlockPress()
        {
            return new CharacterCommand { BlockDown = true, BlockHeld = true };
        }

        private void PlaceEnemy(float x)
        {
            this.enemy.transform.position = new Vector3(x, 0f, 0f);
            Physics.SyncTransforms();
        }

        private int ArrowCount()
        {
            return Object.FindObjectsByType<ArrowProjectile>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        }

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
