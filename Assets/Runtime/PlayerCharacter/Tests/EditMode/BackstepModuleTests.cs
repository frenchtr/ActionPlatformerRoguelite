using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.PlayerCharacter
{
    public class BackstepModuleTests
    {
        private GameObject go;
        private HealthBehaviour healthBehaviour;
        private BackstepModule backstep;
        private AdvanceModule advance;

        [SetUp]
        public void SetUp()
        {
            this.go = new GameObject("BackstepPlayer");
            this.go.SetActive(false);
            this.healthBehaviour = this.go.AddComponent<HealthBehaviour>();
            this.advance = this.go.AddComponent<AdvanceModule>();
            this.backstep = this.go.AddComponent<BackstepModule>();
            this.backstep.Duration = 0.25f;
            this.backstep.Cooldown = 0.85f;
            this.backstep.BackstepSpeed = 8f;

            InvokeMessage(this.healthBehaviour, "Awake");
            InvokeMessage(this.advance, "Awake");
            InvokeMessage(this.backstep, "Awake");
            this.go.SetActive(true);

            Assert.That(this.healthBehaviour.Health, Is.Not.Null);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.go != null)
            {
                Object.DestroyImmediate(this.go);
            }
        }

        [Test]
        public void Backstep_MovesOppositeFacing_AndDoesNotTurn()
        {
            var velocity = this.Simulate(
                new CharacterCommand
                {
                    BackstepDown = true,
                    MoveX = 1f,
                },
                facingSign: 1,
                out var context);

            Assert.That(this.backstep.IsBackstepping, Is.True);
            Assert.That(this.advance.IsAdvancing, Is.False);
            Assert.That(velocity.x, Is.EqualTo(-this.backstep.BackstepSpeed).Within(0.001f));
            Assert.That(velocity.y, Is.EqualTo(0f));
            Assert.That(context.FacingSign, Is.EqualTo(1));
            Assert.That(context.LockFacing, Is.True);
        }

        [Test]
        public void Backstep_WhileFacingLeft_MovesRight()
        {
            var context = this.Context(
                new CharacterCommand { BackstepDown = true, MoveX = -1f },
                facingSign: -1,
                grounded: true);
            var velocity = Vector3.zero;
            this.backstep.ContributeVelocity(context, ref velocity);

            Assert.That(velocity.x, Is.EqualTo(this.backstep.BackstepSpeed).Within(0.001f));
            Assert.That(context.FacingSign, Is.EqualTo(-1));
            Assert.That(context.LockFacing, Is.True);
        }

        [Test]
        public void Backstep_DoesNotGrantInvulnerability()
        {
            this.StartBackstep();
            Assert.That(this.backstep.IsBackstepping, Is.True);
            Assert.That(this.healthBehaviour.Health.IsInvulnerable, Is.False);

            this.healthBehaviour.Health.TakeDamage(null, 5f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(95f));
        }

        [Test]
        public void Cooldown_BlocksASecondHop()
        {
            this.StartBackstep();
            this.TickBackstep(this.backstep.Duration);
            Assert.That(this.backstep.IsBackstepping, Is.False);

            this.StartBackstep();
            Assert.That(this.backstep.IsBackstepping, Is.False);

            this.Before(this.backstep.Cooldown, grounded: true);
            this.StartBackstep();
            Assert.That(this.backstep.IsBackstepping, Is.True);
        }

        [Test]
        public void AirBackstep_IsSpentUntilGrounded()
        {
            this.StartBackstep(grounded: false);
            Assert.That(this.backstep.IsBackstepping, Is.True);
            this.TickBackstep(this.backstep.Duration, grounded: false);
            this.Before(this.backstep.Cooldown, grounded: false);

            this.StartBackstep(grounded: false);
            Assert.That(this.backstep.IsBackstepping, Is.False);

            this.Before(0f, grounded: true);
            this.StartBackstep(grounded: true);
            Assert.That(this.backstep.IsBackstepping, Is.True);
        }

        [Test]
        public void SameFrame_AdvanceAndBackstep_StartsOnlyAdvance()
        {
            var velocity = this.Simulate(
                new CharacterCommand
                {
                    AdvanceDown = true,
                    BackstepDown = true,
                    MoveX = 1f,
                },
                facingSign: 1,
                out _);

            Assert.That(this.advance.IsAdvancing, Is.True);
            Assert.That(this.backstep.IsBackstepping, Is.False);
            Assert.That(velocity.x, Is.EqualTo(this.advance.AdvanceSpeed).Within(0.001f));
        }

        [Test]
        public void BackstepInProgress_RefusesAdvance()
        {
            this.StartBackstep();
            Assert.That(this.backstep.IsBackstepping, Is.True);

            var velocity = this.Simulate(new CharacterCommand { AdvanceDown = true }, facingSign: 1, out _);

            Assert.That(this.advance.IsAdvancing, Is.False);
            Assert.That(this.backstep.IsBackstepping, Is.True);
            Assert.That(velocity.x, Is.EqualTo(-this.backstep.BackstepSpeed).Within(0.001f));
        }

        [Test]
        public void AdvanceInProgress_RefusesBackstep()
        {
            var start = this.Context(new CharacterCommand { AdvanceDown = true }, facingSign: 1, grounded: true);
            var ignored = Vector3.zero;
            this.advance.ContributeVelocity(start, ref ignored);
            Assert.That(this.advance.IsAdvancing, Is.True);

            var velocity = this.Simulate(
                new CharacterCommand { BackstepDown = true, MoveX = -1f },
                facingSign: 1,
                out var context);
            Assert.That(context.FacingSign, Is.EqualTo(1));

            Assert.That(this.advance.IsAdvancing, Is.True);
            Assert.That(this.backstep.IsBackstepping, Is.False);
            Assert.That(velocity.x, Is.EqualTo(this.advance.AdvanceSpeed).Within(0.001f));
            Assert.That(velocity.y, Is.EqualTo(0f));
        }

        private void StartBackstep(bool grounded = true)
        {
            var context = this.Context(
                new CharacterCommand { BackstepDown = true },
                facingSign: 1,
                grounded: grounded);
            var velocity = Vector3.zero;
            this.backstep.ContributeVelocity(context, ref velocity);
        }

        private void TickBackstep(float deltaTime, bool grounded = true)
        {
            var context = this.Context(default, facingSign: 1, grounded: grounded, deltaTime: deltaTime);
            this.backstep.AfterUpdate(context);
        }

        private void Before(float deltaTime, bool grounded)
        {
            var context = this.Context(default, facingSign: 1, grounded: grounded, deltaTime: deltaTime);
            this.backstep.BeforeUpdate(context);
        }

        private Vector3 Simulate(CharacterCommand command, int facingSign, out CharacterSimulationContext context)
        {
            context = this.Context(command, facingSign, grounded: true);
            var velocity = Vector3.zero;
            CharacterMovementController.Simulate(
                context,
                new CharacterModule[] { this.advance, this.backstep },
                Vector3.zero,
                ref velocity);
            return velocity;
        }

        private CharacterSimulationContext Context(
            CharacterCommand command,
            int facingSign,
            bool grounded,
            float deltaTime = 0.016f)
        {
            return new CharacterSimulationContext
            {
                Command = command,
                Motor = new CharacterMotorSnapshot { IsStableOnGround = grounded },
                DeltaTime = deltaTime,
                FacingSign = facingSign,
            };
        }

        private static void InvokeMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, $"Missing method '{methodName}' on {target.GetType().Name}");
            method.Invoke(target, null);
        }
    }
}
