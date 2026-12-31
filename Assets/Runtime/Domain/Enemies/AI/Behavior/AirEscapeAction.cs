using System;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using Action = Unity.Behavior.Action;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior
{
    /// <summary>
    /// Shared bind and cleanup for a stuck escape that presses jump more than once.
    /// </summary>
    public abstract class AirEscapeActionBase : Action
    {
        private const float TakeoffTimeout = 0.45f;

        private bool started;
        private bool finished;
        private float startX;

        protected AICommandBridge Bridge { get; private set; }

        protected StuckSensor Sensor { get; private set; }

        protected KinematicCharacterMotor Motor { get; private set; }

        protected CharacterMovementController Movement { get; private set; }

        protected JumpModule Jump { get; private set; }

        protected float Elapsed { get; private set; }

        protected bool LeftGround { get; private set; }

        protected float StartY { get; private set; }

        protected int MoveSign { get; private set; }

        protected abstract StuckEscape ExpectedEscape { get; }

        protected abstract BlackboardVariable<GameObject> SelfVariable { get; }

        protected abstract float TimeLimit { get; }

        protected override Status OnStart()
        {
            var self = this.SelfVariable != null ? this.SelfVariable.Value : null;
            if (self == null && this.GameObject != null)
            {
                self = this.GameObject;
            }

            if (self == null)
            {
                return Status.Failure;
            }

            this.Sensor = self.GetComponent<StuckSensor>();
            this.Bridge = self.GetComponent<AICommandBridge>();
            this.Motor = self.GetComponent<KinematicCharacterMotor>();
            this.Movement = self.GetComponent<CharacterMovementController>();
            this.Jump = self.GetComponent<JumpModule>();
            if (this.Sensor == null || this.Bridge == null || this.Sensor.Assessment.Escape != this.ExpectedEscape)
            {
                return Status.Failure;
            }

            this.MoveSign = this.Sensor.EscapeMoveSign >= 0 ? 1 : -1;
            this.startX = self.transform.position.x;
            this.StartY = self.transform.position.y;
            this.Elapsed = 0f;
            this.LeftGround = false;
            this.finished = false;
            this.started = true;
            this.Bridge.SetMoveX(this.MoveSign);
            this.OnEscapeStart();
            return Status.Running;
        }

        protected override Status OnUpdate()
        {
            if (!this.started || this.Bridge == null)
            {
                return Status.Failure;
            }

            this.Elapsed += UnityEngine.Time.deltaTime;
            this.Bridge.SetMoveX(this.MoveSign);
            var grounded = this.Motor == null || this.Motor.GroundingStatus.IsStableOnGround;
            if (!grounded)
            {
                this.LeftGround = true;
            }

            if (!this.LeftGround && this.Elapsed >= TakeoffTimeout)
            {
                return this.Finish(Status.Failure);
            }

            if (this.Elapsed >= this.TimeLimit)
            {
                return this.Finish(Status.Failure);
            }

            return this.OnEscapeUpdate(grounded);
        }

        protected override void OnEnd()
        {
            if (this.started && !this.finished)
            {
                this.Finish(Status.Failure);
            }
        }

        protected abstract void OnEscapeStart();

        protected abstract Status OnEscapeUpdate(bool grounded);

        protected float VerticalVelocity
        {
            get
            {
                return this.Motor != null ? this.Motor.BaseVelocity.y : 0f;
            }
        }

        protected float ImpulseRise
        {
            get
            {
                var speed = this.Jump != null ? this.Jump.AirJumpSpeed : 12f;
                var gravity = 30f;
                if (this.Movement != null && this.Movement.Gravity.y < -0.01f)
                {
                    gravity = -this.Movement.Gravity.y;
                }

                return (speed * speed) / (2f * gravity);
            }
        }

        protected float MaxFeetY
        {
            get
            {
                var body = this.Sensor != null ? this.Sensor.BodyHeight : StuckEscapePlanner.DefaultBodyHeight;
                var headPastRay = body - 0.2f;
                if (headPastRay < 0f)
                {
                    headPastRay = 0f;
                }

                var clearance = this.Sensor != null ? this.Sensor.EscapeCeiling : 99f;
                return this.StartY + clearance - headPastRay;
            }
        }

        protected Vector3 Position
        {
            get
            {
                var self = this.SelfVariable != null ? this.SelfVariable.Value : this.GameObject;
                return self != null ? self.transform.position : Vector3.zero;
            }
        }

        protected bool ClearedOnLanding()
        {
            var position = this.Position;
            var movedForward = (position.x - this.startX) * this.MoveSign >= 0.35f;
            var rose = position.y - this.StartY >= 0.35f;
            var target = this.Sensor != null ? this.Sensor.EscapeRise : 0f;
            var reachedTop = target > 0.5f && position.y - this.StartY >= target - 0.5f;
            return movedForward || rose || reachedTop;
        }

        protected Status Finish(Status status)
        {
            if (this.finished)
            {
                return status;
            }

            this.finished = true;
            if (this.Jump != null)
            {
                this.Jump.SuppressWallJump = false;
            }

            this.Bridge?.ReleaseJump();
            this.Bridge?.Stop();
            this.Sensor?.NotifyHopFinished(this.ExpectedEscape);
            return status;
        }
    }

    /// <summary>
    /// Ground hop, then one air jump timed so the second apex clears the lip and stays under the ceiling.
    /// Wall jump is suppressed so a face the enemy is pressed against does not kick them backward.
    /// </summary>
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "AI Double Jump Obstacle",
        description: "Double-jumps a rise a single hop cannot clear, keeping the arc under the ceiling.",
        story: "[Self] double jumps the obstacle",
        category: "Action/AI",
        id: "c10a4100a1f04c9a8b1e2d3f4a5b0104")]
    public sealed partial class DoubleJumpEscapeAction : AirEscapeActionBase
    {
        private bool airJumped;

        [SerializeReference]
        public BlackboardVariable<GameObject> Self;

        protected override StuckEscape ExpectedEscape => StuckEscape.DoubleJump;

        protected override BlackboardVariable<GameObject> SelfVariable => this.Self;

        protected override float TimeLimit => 2.2f;

        protected override void OnEscapeStart()
        {
            this.airJumped = false;
            if (this.Jump != null)
            {
                this.Jump.SuppressWallJump = true;
            }

            this.Bridge.RequestJump();
        }

        protected override Status OnEscapeUpdate(bool grounded)
        {
            if (this.LeftGround && grounded)
            {
                return this.Finish(this.ClearedOnLanding() ? Status.Success : Status.Failure);
            }

            if (!this.LeftGround || this.airJumped)
            {
                return Status.Running;
            }

            var position = this.Position;
            var rise = this.ImpulseRise;
            var target = this.StartY + (this.Sensor != null ? this.Sensor.EscapeRise : StuckEscapePlanner.MaxJumpUp);
            var predicted = this.VerticalVelocity > 0f
                ? position.y + ((this.VerticalVelocity * this.VerticalVelocity) / (2f * this.GravityMagnitude))
                : position.y;
            var minY = target - rise + 0.2f;
            var maxY = this.MaxFeetY - 0.15f;
            var inWindow = position.y >= minY && position.y <= maxY;
            var lastChance = this.VerticalVelocity < 1.5f && predicted < target + 0.1f && position.y <= maxY;
            if ((inWindow || lastChance) && position.y + rise < this.MaxFeetY)
            {
                this.Bridge.RequestJump();
                this.airJumped = true;
            }

            return Status.Running;
        }

        private float GravityMagnitude
        {
            get
            {
                if (this.Movement != null && this.Movement.Gravity.y < -0.01f)
                {
                    return -this.Movement.Gravity.y;
                }

                return 30f;
            }
        }
    }

    /// <summary>
    /// Jumps into a tall face and wall-jumps up it until the feet can land on top.
    /// Each wall jump is held until the current hop is near its apex, and only if the next apex fits.
    /// </summary>
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "AI Wall Climb Obstacle",
        description: "Wall-jumps up a face taller than a double jump when the top is below the ceiling.",
        story: "[Self] wall climbs the obstacle",
        category: "Action/AI",
        id: "c10a4100a1f04c9a8b1e2d3f4a5b0105")]
    public sealed partial class WallClimbEscapeAction : AirEscapeActionBase
    {
        private const float MinJumpInterval = 0.3f;

        private float lastJumpTime;

        [SerializeReference]
        public BlackboardVariable<GameObject> Self;

        protected override StuckEscape ExpectedEscape => StuckEscape.WallClimb;

        protected override BlackboardVariable<GameObject> SelfVariable => this.Self;

        protected override float TimeLimit => 4f;

        protected override void OnEscapeStart()
        {
            this.lastJumpTime = 0f;
            if (this.Jump != null)
            {
                this.Jump.SuppressWallJump = false;
            }

            this.Bridge.RequestJump();
        }

        protected override Status OnEscapeUpdate(bool grounded)
        {
            if (this.LeftGround && grounded && this.Elapsed > 0.25f)
            {
                return this.Finish(this.ClearedOnLanding() ? Status.Success : Status.Failure);
            }

            var position = this.Position;
            var rise = position.y - this.StartY;
            var target = this.Sensor != null ? this.Sensor.EscapeRise : 0f;
            var belowLip = rise < target - 0.35f;
            var nearApex = this.LeftGround && this.VerticalVelocity < 2f;
            var nextApexFits = position.y + this.ImpulseRise < this.MaxFeetY - 0.15f;
            var touchedWall = this.Movement != null && this.Movement.CanWallJump;
            if (nearApex
                && belowLip
                && nextApexFits
                && touchedWall
                && this.Elapsed - this.lastJumpTime >= MinJumpInterval)
            {
                this.Bridge.RequestJump();
                this.lastJumpTime = this.Elapsed;
            }

            return Status.Running;
        }
    }
}
