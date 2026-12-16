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
        private DashModule dash;

        [SetUp]
        public void SetUp()
        {
            this.go = new GameObject("BackstepPlayer");
            this.go.SetActive(false);
            this.healthBehaviour = this.go.AddComponent<HealthBehaviour>();
            this.dash = this.go.AddComponent<DashModule>();
            this.backstep = this.go.AddComponent<BackstepModule>();
            this.backstep.Duration = 0.08f;
            this.backstep.Cooldown = 0.45f;
            this.backstep.BackstepSpeed = 14f;
            this.backstep.InvulnerabilityDelay = 0f;
            this.backstep.InvulnerabilityDuration = 0.08f;

            InvokeMessage(this.healthBehaviour, "Awake");
            InvokeMessage(this.dash, "Awake");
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
            Assert.That(this.dash.IsDashing, Is.False);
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
        public void Invulnerability_LastsThroughAfterimageFade()
        {
            var afterimage = this.go.AddComponent<DashAfterimage>();
            afterimage.FadeDuration = 0.2f;
            this.backstep.Duration = 0.08f;
            this.backstep.InvulnerabilityDuration = 0.08f;

            this.StartBackstep();
            this.Advance(0.08f);

            Assert.That(this.backstep.IsBackstepping, Is.False);
            Assert.That(this.healthBehaviour.Health.IsInvulnerable, Is.True);

            this.Advance(0.2f);
            Assert.That(this.healthBehaviour.Health.IsInvulnerable, Is.False);
        }

        [Test]
        public void BackstepEnd_KillsVelocityOnTheNextStep()
        {
            this.StartBackstep();
            this.Advance(this.backstep.Duration);
            Assert.That(this.backstep.IsBackstepping, Is.False);

            var context = this.Context(default, facingSign: 1, grounded: true);
            var velocity = new Vector3(-this.backstep.BackstepSpeed, 4f, 1f);
            this.backstep.ContributeVelocity(context, ref velocity);

            Assert.That(velocity, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void Backstep_BlocksDamageForInvulnerabilityDuration_ThenAllowsDamage()
        {
            this.StartBackstep();
            Assert.That(this.backstep.IsBackstepping, Is.True);
            Assert.That(this.healthBehaviour.Health.IsInvulnerable, Is.True);
            Assert.That(this.healthBehaviour.Health.IsInvulnerabilityLatched, Is.False);

            this.healthBehaviour.Health.TakeDamage(null, 5f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(100f));

            this.Advance(this.backstep.InvulnerabilityDuration);
            Assert.That(this.backstep.IsBackstepping, Is.False);
            Assert.That(this.healthBehaviour.Health.IsInvulnerable, Is.False);

            this.healthBehaviour.Health.TakeDamage(null, 5f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(95f));
        }

        [Test]
        public void BackstepEnd_DoesNotClearStickyInvulnerability()
        {
            this.healthBehaviour.Health.IsInvulnerable = true;

            this.StartBackstep();
            this.Advance(this.backstep.InvulnerabilityDuration);

            Assert.That(this.backstep.IsBackstepping, Is.False);
            Assert.That(this.healthBehaviour.Health.IsInvulnerabilityLatched, Is.True);
            Assert.That(this.healthBehaviour.Health.IsInvulnerable, Is.True);

            this.healthBehaviour.Health.TakeDamage(null, 5f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(100f));
        }

        [Test]
        public void OnDisable_ReleasesBackstepInvulnerabilitySource()
        {
            this.StartBackstep();
            Assert.That(this.backstep.IsBackstepping, Is.True);

            InvokeMessage(this.backstep, "OnDisable");

            this.healthBehaviour.Health.TakeDamage(null, 5f, null);
            Assert.That(this.healthBehaviour.Health.Current.Value, Is.EqualTo(95f));
        }

        [Test]
        public void Cooldown_BlocksASecondHop()
        {
            this.StartBackstep();
            this.Advance(this.backstep.Duration);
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
            this.Advance(this.backstep.Duration, grounded: false);
            this.Before(this.backstep.Cooldown, grounded: false);

            this.StartBackstep(grounded: false);
            Assert.That(this.backstep.IsBackstepping, Is.False);

            this.Before(0f, grounded: true);
            this.StartBackstep(grounded: true);
            Assert.That(this.backstep.IsBackstepping, Is.True);
        }

        [Test]
        public void SameFrame_DashAndBackstep_StartsOnlyDash()
        {
            var velocity = this.Simulate(
                new CharacterCommand
                {
                    DashDown = true,
                    BackstepDown = true,
                    MoveX = 1f,
                },
                facingSign: 1,
                out _);

            Assert.That(this.dash.IsDashing, Is.True);
            Assert.That(this.backstep.IsBackstepping, Is.False);
            Assert.That(velocity.x, Is.EqualTo(this.dash.DashSpeed).Within(0.001f));
        }

        [Test]
        public void BackstepInProgress_RefusesDash()
        {
            this.StartBackstep();
            Assert.That(this.backstep.IsBackstepping, Is.True);

            var velocity = this.Simulate(new CharacterCommand { DashDown = true }, facingSign: 1, out _);

            Assert.That(this.dash.IsDashing, Is.False);
            Assert.That(this.backstep.IsBackstepping, Is.True);
            Assert.That(velocity.x, Is.EqualTo(-this.backstep.BackstepSpeed).Within(0.001f));
        }

        [Test]
        public void DashInProgress_RefusesBackstep()
        {
            var start = this.Context(new CharacterCommand { DashDown = true }, facingSign: 1, grounded: true);
            var ignored = Vector3.zero;
            this.dash.ContributeVelocity(start, ref ignored);
            Assert.That(this.dash.IsDashing, Is.True);

            var velocity = this.Simulate(
                new CharacterCommand { BackstepDown = true, MoveX = -1f },
                facingSign: 1,
                out var context);
            Assert.That(context.FacingSign, Is.EqualTo(1));

            Assert.That(this.dash.IsDashing, Is.True);
            Assert.That(this.backstep.IsBackstepping, Is.False);
            Assert.That(velocity.x, Is.EqualTo(this.dash.DashSpeed).Within(0.001f));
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

        private void Advance(float deltaTime, bool grounded = true)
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
                new CharacterModule[] { this.dash, this.backstep },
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
