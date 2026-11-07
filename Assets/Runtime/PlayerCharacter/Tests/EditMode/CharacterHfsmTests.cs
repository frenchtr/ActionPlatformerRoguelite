using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class CharacterHfsmTests
    {
        private GameObject host;
        private CharacterStateMachine machine;
        private LocomotionModule locomotionModule;
        private JumpModule jumpModule;
        private DashModule dashModule;
        private Vector3 gravity;

        [SetUp]
        public void SetUp()
        {
            this.host = new GameObject("CharacterHfsmTestHost");
            this.locomotionModule = this.host.AddComponent<LocomotionModule>();
            this.jumpModule = this.host.AddComponent<JumpModule>();
            this.dashModule = this.host.AddComponent<DashModule>();
            this.machine = new CharacterStateMachine();
            this.locomotionModule.Register(this.machine);
            this.jumpModule.Register(this.machine);
            this.dashModule.Register(this.machine);
            this.gravity = new Vector3(0f, -30f, 0f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(this.host);
        }

        [Test]
        public void Idle_TransitionsTo_Moving_WhenMoveXPressed()
        {
            var velocity = Vector3.zero;
            this.Simulate(GroundedContext(moveX: 0f), ref velocity);
            Assert.That(this.machine.ActiveLeaf, Is.InstanceOf<IdleState>());

            this.Simulate(GroundedContext(moveX: 1f), ref velocity);
            Assert.That(this.machine.ActiveLeaf, Is.InstanceOf<MovingState>());
        }

        [Test]
        public void Moving_TransitionsTo_Idle_WhenMoveXReleased()
        {
            var velocity = Vector3.zero;
            this.Simulate(GroundedContext(moveX: 1f), ref velocity);
            this.Simulate(GroundedContext(moveX: 0f), ref velocity);
            Assert.That(this.machine.ActiveLeaf, Is.InstanceOf<IdleState>());
        }

        [Test]
        public void Grounded_TransitionsTo_Airborne_WhenLeftGround()
        {
            var velocity = Vector3.zero;
            this.Simulate(GroundedContext(moveX: 0f), ref velocity);

            var context = AirborneContext(moveX: 0f, velocityYHint: 0f);
            this.Simulate(context, ref velocity);
            Assert.That(this.machine.ActiveLeaf, Is.InstanceOf<FallingState>());
        }

        [Test]
        public void Airborne_TransitionsTo_Grounded_WhenLanded()
        {
            var velocity = Vector3.zero;
            this.Simulate(AirborneContext(moveX: 0f, velocityYHint: -1f), ref velocity);
            Assert.That(this.machine.IsUnder(this.machine.Locomotion.Airborne));

            this.Simulate(GroundedContext(moveX: 0f), ref velocity);
            Assert.That(this.machine.ActiveLeaf, Is.InstanceOf<IdleState>());
        }

        [Test]
        public void Rising_TransitionsTo_Falling_WhenVelocityYNonPositive()
        {
            var velocity = new Vector3(0f, 5f, 0f);
            this.Simulate(AirborneContext(moveX: 0f, velocityYHint: 5f), ref velocity);
            Assert.That(this.machine.ActiveLeaf, Is.InstanceOf<RisingState>());

            velocity.y = -0.1f;
            this.Simulate(AirborneContext(moveX: 0f, velocityYHint: -0.1f), ref velocity);
            Assert.That(this.machine.ActiveLeaf, Is.InstanceOf<FallingState>());
        }

        [Test]
        public void GroundJump_AppliesImpulse_AndEntersRising()
        {
            var velocity = Vector3.zero;
            var context = GroundedContext(moveX: 0f);
            context.Command.JumpDown = true;
            this.Simulate(context, ref velocity);

            Assert.That(velocity.y, Is.EqualTo(this.jumpModule.JumpSpeed + this.gravity.y * context.DeltaTime).Within(0.001f));
            Assert.That(context.UngroundRequested, Is.True);
            Assert.That(this.machine.ActiveLeaf, Is.InstanceOf<RisingState>());
        }

        [Test]
        public void CoyoteJump_AllowsJumpShortlyAfterLeavingGround()
        {
            var velocity = Vector3.zero;
            this.Simulate(GroundedContext(moveX: 0f), ref velocity);

            // Leave ground without jumping; stay within coyote time.
            this.Simulate(AirborneContext(moveX: 0f, velocityYHint: 0f, deltaTime: 0.05f), ref velocity);

            var context = AirborneContext(moveX: 0f, velocityYHint: 0f, deltaTime: 0.05f);
            context.Command.JumpDown = true;
            this.Simulate(context, ref velocity);

            Assert.That(velocity.y, Is.EqualTo(this.jumpModule.JumpSpeed + this.gravity.y * context.DeltaTime).Within(0.001f));
            Assert.That(this.machine.ActiveLeaf, Is.InstanceOf<RisingState>());
        }

        [Test]
        public void JumpBuffer_ConsumesBufferedJumpOnLandingWindow()
        {
            Object.DestroyImmediate(this.host);
            this.host = new GameObject("CharacterHfsmBufferHost");
            this.locomotionModule = this.host.AddComponent<LocomotionModule>();
            this.jumpModule = this.host.AddComponent<JumpModule>();
            this.jumpModule.MaxAirJumps = 0;
            this.dashModule = this.host.AddComponent<DashModule>();
            this.machine = new CharacterStateMachine();
            this.locomotionModule.Register(this.machine);
            this.jumpModule.Register(this.machine);
            this.dashModule.Register(this.machine);

            var velocity = Vector3.zero;
            this.Simulate(GroundedContext(moveX: 0f), ref velocity);

            // Leave ground and expire coyote without jumping.
            this.Simulate(AirborneContext(moveX: 0f, velocityYHint: -1f, deltaTime: 0.2f), ref velocity);

            var buffered = AirborneContext(moveX: 0f, velocityYHint: -1f, deltaTime: 0.05f);
            buffered.Command.JumpDown = true;
            var yBeforeBuffer = velocity.y;
            this.Simulate(buffered, ref velocity);
            // No air jumps — buffer is stored, velocity only changes from gravity.
            Assert.That(velocity.y, Is.EqualTo(yBeforeBuffer + this.gravity.y * buffered.DeltaTime).Within(0.001f));

            // Land while buffer is still active — ground jump fires this tick.
            var land = GroundedContext(moveX: 0f, deltaTime: 0.05f);
            land.Command.JumpHeld = true;
            this.Simulate(land, ref velocity);
            Assert.That(velocity.y, Is.EqualTo(this.jumpModule.JumpSpeed + this.gravity.y * land.DeltaTime).Within(0.001f));
            Assert.That(this.machine.ActiveLeaf, Is.InstanceOf<RisingState>());
        }

        [Test]
        public void WallJump_AppliesPushAndUpImpulse()
        {
            var velocity = Vector3.zero;
            var context = AirborneContext(moveX: 0f, velocityYHint: -1f);
            context.Motor.CanWallJump = true;
            context.Motor.WallNormal = Vector3.right;
            context.Command.JumpDown = true;
            this.Simulate(context, ref velocity);

            Assert.That(velocity.y, Is.EqualTo(this.jumpModule.WallJumpUpSpeed + this.gravity.y * context.DeltaTime).Within(0.001f));
            Assert.That(velocity.x, Is.EqualTo(this.jumpModule.WallJumpPushSpeed));
            Assert.That(context.FacingSign, Is.EqualTo(1));
        }

        [Test]
        public void Dash_InterruptsGrounded_AndBlocksJump()
        {
            var velocity = Vector3.zero;
            this.Simulate(GroundedContext(moveX: 1f), ref velocity);

            var dashContext = GroundedContext(moveX: 1f, deltaTime: 0.02f);
            dashContext.Command.DashDown = true;
            this.Simulate(dashContext, ref velocity);
            Assert.That(this.machine.ActiveLeaf, Is.InstanceOf<DashState>());
            Assert.That(velocity.x, Is.EqualTo(this.dashModule.DashSpeed).Within(0.001f));
            Assert.That(velocity.y, Is.EqualTo(0f));

            var jumpDuringDash = GroundedContext(moveX: 1f, deltaTime: 0.02f);
            jumpDuringDash.Command.JumpDown = true;
            this.Simulate(jumpDuringDash, ref velocity);
            Assert.That(this.machine.ActiveLeaf, Is.InstanceOf<DashState>());
            Assert.That(velocity.y, Is.EqualTo(0f));
        }

        [Test]
        public void Dash_ExitsToAirborne_WhenNotGrounded()
        {
            var velocity = Vector3.zero;
            this.Simulate(AirborneContext(moveX: 0f, velocityYHint: -1f), ref velocity);

            var dashContext = AirborneContext(moveX: 1f, velocityYHint: 0f, deltaTime: 0.02f);
            dashContext.Command.DashDown = true;
            this.Simulate(dashContext, ref velocity);
            Assert.That(this.machine.ActiveLeaf, Is.InstanceOf<DashState>());

            // Exhaust dash duration.
            var steps = Mathf.CeilToInt(this.dashModule.Duration / 0.02f) + 1;
            for (var i = 0; i < steps; i++)
            {
                this.Simulate(AirborneContext(moveX: 1f, velocityYHint: 0f, deltaTime: 0.02f), ref velocity);
            }

            Assert.That(this.machine.IsUnder(this.machine.Locomotion.Airborne));
            Assert.That(this.machine.ActiveLeaf, Is.Not.InstanceOf<DashState>());
        }

        [Test]
        public void AirDash_OnlyAvailableOnce_UntilLanding()
        {
            var velocity = Vector3.zero;
            this.Simulate(AirborneContext(moveX: 1f, velocityYHint: -1f), ref velocity);

            var first = AirborneContext(moveX: 1f, velocityYHint: 0f, deltaTime: 0.02f);
            first.Command.DashDown = true;
            this.Simulate(first, ref velocity);
            Assert.That(this.machine.ActiveLeaf, Is.InstanceOf<DashState>());

            var steps = Mathf.CeilToInt(this.dashModule.Duration / 0.02f) + 1;
            for (var i = 0; i < steps; i++)
            {
                this.Simulate(AirborneContext(moveX: 1f, velocityYHint: 0f, deltaTime: 0.02f), ref velocity);
            }

            // Wait out cooldown while still airborne.
            var cooldownSteps = Mathf.CeilToInt(this.dashModule.Cooldown / 0.02f) + 1;
            for (var i = 0; i < cooldownSteps; i++)
            {
                this.Simulate(AirborneContext(moveX: 1f, velocityYHint: -1f, deltaTime: 0.02f), ref velocity);
            }

            var second = AirborneContext(moveX: 1f, velocityYHint: -1f, deltaTime: 0.02f);
            second.Command.DashDown = true;
            this.Simulate(second, ref velocity);
            Assert.That(this.machine.ActiveLeaf, Is.Not.InstanceOf<DashState>());
        }

        [Test]
        public void Attack_RemainsAvailableDuringDash_ForDashStrike()
        {
            var attack = this.host.AddComponent<AttackModule>();
            attack.Register(this.machine);

            var velocity = Vector3.zero;
            this.Simulate(GroundedContext(moveX: 1f), ref velocity);

            var dashContext = GroundedContext(moveX: 1f, deltaTime: 0.02f);
            dashContext.Command.DashDown = true;
            this.Simulate(dashContext, ref velocity);
            Assert.That(this.machine.ActiveLeaf, Is.InstanceOf<DashState>());

            var attackDuringDash = GroundedContext(moveX: 1f, deltaTime: 0.02f);
            attackDuringDash.Command.AttackDown = true;
            this.Simulate(attackDuringDash, ref velocity);

            Assert.That(this.machine.ActiveLeaf, Is.InstanceOf<DashState>());
            Assert.That(attack.IsAttacking, Is.True);
        }

        [Test]
        public void MoveHelper_GroundMovement_ApproachesTargetSpeed()
        {
            var helper = new MoveHelper
            {
                MaxStableSpeed = 8f,
                StableMovementSharpness = 15f,
                AirAcceleration = 40f,
            };

            var context = new CharacterSimulationContext
            {
                Command = new CharacterCommand { MoveX = 1f },
                Motor = new CharacterMotorSnapshot
                {
                    IsStableOnGround = true,
                    GroundNormal = Vector3.up,
                    CharacterUp = Vector3.up,
                },
                DeltaTime = 1f,
            };

            var velocity = Vector3.zero;
            helper.ApplyGroundMovement(context, ref velocity);
            Assert.That(velocity.x, Is.GreaterThan(0f));
            Assert.That(velocity.x, Is.LessThanOrEqualTo(8.001f));
        }

        private void Simulate(CharacterSimulationContext context, ref Vector3 velocity)
        {
            context.StateMachine = this.machine;
            CharacterMovementController.Simulate(context, this.machine, this.gravity, ref velocity);
        }

        private static CharacterSimulationContext GroundedContext(float moveX, float deltaTime = 0.016f)
        {
            return new CharacterSimulationContext
            {
                Command = new CharacterCommand { MoveX = moveX },
                Motor = new CharacterMotorSnapshot
                {
                    IsStableOnGround = true,
                    FoundAnyGround = true,
                    CharacterUp = Vector3.up,
                    GroundNormal = Vector3.up,
                },
                DeltaTime = deltaTime,
                FacingSign = 1,
            };
        }

        private static CharacterSimulationContext AirborneContext(float moveX, float velocityYHint, float deltaTime = 0.016f)
        {
            return new CharacterSimulationContext
            {
                Command = new CharacterCommand { MoveX = moveX },
                Motor = new CharacterMotorSnapshot
                {
                    IsStableOnGround = false,
                    FoundAnyGround = false,
                    CharacterUp = Vector3.up,
                    GroundNormal = Vector3.up,
                },
                DeltaTime = deltaTime,
                FacingSign = 1,
            };
        }
    }
}
