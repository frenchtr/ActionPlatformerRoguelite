using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Combat
{
    public class AttackCommitmentRulesTests
    {
        [Test]
        public void IsCommitted_OnlyWhileTheCastIsOutOfIdle()
        {
            Assert.That(AttackCommitment.IsCommitted(AbilityState.Idle), Is.False);
            Assert.That(AttackCommitment.IsCommitted(AbilityState.Windup), Is.True);
            Assert.That(AttackCommitment.IsCommitted(AbilityState.Firing), Is.True);
            Assert.That(AttackCommitment.IsCommitted(AbilityState.Channeling), Is.True);
            Assert.That(AttackCommitment.IsCommitted(AbilityState.Recovery), Is.True);
        }
    }

    public class AttackCommitmentSimulationTests
    {
        private GameObject player;
        private WeaponModule weapon;
        private AdvanceModule dash;
        private JumpModule jump;
        private BackstepModule backstep;
        private BlockModule block;
        private MoveModule move;
        private HealthBehaviour health;

        [SetUp]
        public void SetUp()
        {
            this.player = new GameObject(nameof(AttackCommitmentSimulationTests));
            this.player.SetActive(false);
            this.health = this.player.AddComponent<HealthBehaviour>();
            this.dash = this.player.AddComponent<AdvanceModule>();
            this.jump = this.player.AddComponent<JumpModule>();
            this.backstep = this.player.AddComponent<BackstepModule>();
            this.block = this.player.AddComponent<BlockModule>();
            this.move = this.player.AddComponent<MoveModule>();
            this.weapon = this.player.AddComponent<WeaponModule>();
            WeaponCast.Populate(this.player);
            var windup = this.player.GetComponentInChildren<TimedWindup>(true);
            windup.SetDuration(0.4f);
            this.player.SetActive(true);
            if (this.health.Health == null)
            {
                InvokeMessage(this.health, "Awake");
            }

            InvokeMessage(this.health, "Start");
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
        public void Windup_RefusesDashJumpBackstepAndWalk_AndStaysHittable()
        {
            var before = this.health.Health.Current.Value;
            var context = this.Simulate(new CharacterCommand
            {
                AttackDown = true,
                AdvanceDown = true,
                JumpDown = true,
                BackstepDown = true,
                BlockHeld = true,
                MoveX = -1f,
            }, 0.05f);

            Assert.That(this.weapon.IsCommitted, Is.True);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Windup));
            Assert.That(context.AttackCommitted, Is.True);
            Assert.That(context.SuppressLocomotion, Is.True);
            Assert.That(context.LockFacing, Is.True);
            Assert.That(context.FacingSign, Is.EqualTo(1));
            Assert.That(this.dash.IsAdvancing, Is.False);
            Assert.That(this.backstep.IsBackstepping, Is.False);
            Assert.That(this.block.IsBlocking, Is.False);
            Assert.That(context.Velocity.x, Is.EqualTo(0f).Within(0.001f));
            Assert.That(context.Velocity.y, Is.EqualTo(0f).Within(0.001f));
            Assert.That(this.health.Health.IsInvulnerable, Is.False);

            this.health.Health.TakeDamage(null, 20f, null);
            Assert.That(this.health.Health.Current.Value, Is.EqualTo(before - 20f).Within(0.001f));
        }

        [Test]
        public void HeldBlock_StaysDownForTheRestOfTheCast()
        {
            this.Simulate(new CharacterCommand
            {
                AttackDown = true,
                BlockHeld = true,
            }, 0.05f);

            var held = this.Simulate(new CharacterCommand { BlockHeld = true }, 0.05f);

            Assert.That(this.weapon.IsCommitted, Is.True);
            Assert.That(this.block.IsBlocking, Is.False);
            Assert.That(held.AttackCommitted, Is.True);
        }

        [Test]
        public void AfterTheCastEnds_DashStartsAgain()
        {
            this.Simulate(new CharacterCommand { AttackDown = true }, 0.05f);
            Assert.That(this.weapon.IsCommitted, Is.True);

            for (var i = 0; i < 20 && this.weapon.IsCommitted; i++)
            {
                this.Simulate(new CharacterCommand(), 0.2f);
            }

            Assert.That(this.weapon.IsCommitted, Is.False);
            Assert.That(this.weapon.ActiveAbility.State, Is.EqualTo(AbilityState.Idle));

            this.Simulate(new CharacterCommand { AdvanceDown = true }, 0.05f);
            Assert.That(this.dash.IsAdvancing, Is.True);
        }

        [Test]
        public void BowDraw_DoesNotCommit_SoADashStillStarts()
        {
            var bow = new GameObject("Bow");
            try
            {
                bow.SetActive(false);
                WeaponCast.ApplyBow(bow);
                this.weapon.Equip(bow);

                var context = this.Simulate(new CharacterCommand
                {
                    AttackDown = true,
                    AttackHeld = true,
                    AdvanceDown = true,
                }, 0.05f);

                Assert.That(this.weapon.IsDrawing, Is.True);
                Assert.That(this.weapon.IsCommitted, Is.False);
                Assert.That(context.AttackCommitted, Is.False);
                Assert.That(this.dash.IsAdvancing, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(bow);
            }
        }

        private Simulated Simulate(CharacterCommand command, float deltaTime)
        {
            var context = new CharacterSimulationContext
            {
                Command = command,
                DeltaTime = deltaTime,
                FacingSign = 1,
                Motor = new CharacterMotorSnapshot
                {
                    IsStableOnGround = true,
                },
            };
            var velocity = Vector3.zero;
            CharacterMovementController.Simulate(
                context,
                new List<CharacterModule> { this.dash, this.jump, this.backstep, this.block, this.move, this.weapon },
                Vector3.zero,
                ref velocity);
            return new Simulated(context, velocity);
        }

        private static void InvokeMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }

        private readonly struct Simulated
        {
            public Simulated(CharacterSimulationContext context, Vector3 velocity)
            {
                this.AttackCommitted = context.AttackCommitted;
                this.SuppressLocomotion = context.SuppressLocomotion;
                this.LockFacing = context.LockFacing;
                this.FacingSign = context.FacingSign;
                this.Velocity = velocity;
            }

            public bool AttackCommitted { get; }

            public bool SuppressLocomotion { get; }

            public bool LockFacing { get; }

            public int FacingSign { get; }

            public Vector3 Velocity { get; }
        }
    }
}
