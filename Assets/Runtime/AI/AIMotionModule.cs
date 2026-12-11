using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Handles high-commitment AI motion overrides inside the KCC simulation loop:
    /// horizontal bursts (charges, lunges), parabolic leap arcs, and boundary-safe teleports.
    /// </summary>
    [RequireComponent(typeof(CharacterMovementController))]
    public sealed class AIMotionModule : CharacterModule
    {
        private enum MotionMode
        {
            None = 0,
            HorizontalBurst = 1,
            LeapArc = 2,
        }

        [SerializeField]
        private CharacterMovementController movementController;

        [SerializeField]
        private KinematicCharacterMotor motor;

        private MotionMode activeMode;
        private int burstDirection = 1;
        private float burstSpeed;
        private float burstRemaining;
        private bool burstStopOnWall = true;

        private Vector3 arcStartPosition;
        private float arcTargetX;
        private float arcJumpHeight;
        private float arcDuration;
        private float arcElapsed;
        private bool arcUngroundPending;

        public override int Priority => 0;

        public bool IsOverrideActive => this.activeMode != MotionMode.None;

        public bool IsLeapArcActive => this.activeMode == MotionMode.LeapArc;

        public bool IsGrounded { get; private set; }

        public bool HasWallContact { get; private set; }

        public Vector3 WallContactNormal { get; private set; }

        public bool HitWallDuringBurst { get; private set; }

        private void Awake()
        {
            if (this.movementController == null)
            {
                this.movementController = this.GetComponent<CharacterMovementController>();
            }

            if (this.motor == null)
            {
                this.motor = this.GetComponent<KinematicCharacterMotor>();
            }

            // Leap and burst landings are authored. The player's slot assist would
            // pull those arcs onto a nearby lip.
            if (this.movementController != null)
            {
                this.movementController.LedgeSlotAssistEnabled = false;
            }
        }

        private void OnDisable()
        {
            this.CancelMotion();
        }

        public void StartHorizontalBurst(int directionSign, float speed, float duration, bool stopOnWall = true)
        {
            this.activeMode = MotionMode.HorizontalBurst;
            this.burstDirection = directionSign >= 0 ? 1 : -1;
            this.burstSpeed = Mathf.Max(0f, speed);
            this.burstRemaining = Mathf.Max(0f, duration);
            this.burstStopOnWall = stopOnWall;
            this.HitWallDuringBurst = false;

            if (this.movementController != null)
            {
                this.movementController.SetFacingSign(this.burstDirection);
            }
        }

        public void StartLeapArc(float targetX, float jumpHeight, float duration)
        {
            var startPos = this.motor != null ? this.motor.TransientPosition : this.transform.position;
            this.activeMode = MotionMode.LeapArc;
            this.arcStartPosition = startPos;
            this.arcTargetX = targetX;
            this.arcJumpHeight = Mathf.Max(0.25f, jumpHeight);
            this.arcDuration = Mathf.Max(0.05f, duration);
            this.arcElapsed = 0f;
            this.arcUngroundPending = true;
            this.HitWallDuringBurst = false;

            var facing = targetX >= startPos.x ? 1 : -1;
            if (Mathf.Abs(targetX - startPos.x) > 0.001f && this.movementController != null)
            {
                this.movementController.SetFacingSign(facing);
            }
        }

        public void RequestTeleport(Vector3 destination)
        {
            if (this.movementController != null)
            {
                this.movementController.QueueTeleport(destination);
            }
            else if (this.motor != null)
            {
                this.motor.SetPosition(destination);
            }
            else
            {
                this.transform.position = destination;
            }
        }

        public void CancelMotion()
        {
            this.activeMode = MotionMode.None;
            this.burstRemaining = 0f;
            this.arcUngroundPending = false;
        }

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            this.IsGrounded = context.Motor.IsStableOnGround;
            this.HasWallContact = context.Motor.HasWallContact;
            this.WallContactNormal = context.Motor.WallContactNormal;
        }

        public override void ContributeVelocity(CharacterSimulationContext context, ref Vector3 velocity)
        {
            switch (this.activeMode)
            {
                case MotionMode.HorizontalBurst:
                    this.TickHorizontalBurst(context, ref velocity);
                    break;
                case MotionMode.LeapArc:
                    this.TickLeapArc(context, ref velocity);
                    break;
            }
        }

        private void TickHorizontalBurst(CharacterSimulationContext context, ref Vector3 velocity)
        {
            if (this.burstStopOnWall
                && context.Motor.HasWallContact
                && Mathf.Sign(context.Motor.WallContactNormal.x) == -this.burstDirection)
            {
                this.HitWallDuringBurst = true;
                this.activeMode = MotionMode.None;
                velocity.x = 0f;
                return;
            }

            if (this.burstRemaining <= 0f)
            {
                this.activeMode = MotionMode.None;
                velocity.x = 0f;
                return;
            }

            this.burstRemaining -= context.DeltaTime;
            context.SuppressLocomotion = true;
            context.SuppressGravity = true;
            context.LockFacing = true;
            context.FacingSign = this.burstDirection;
            velocity = new Vector3(this.burstDirection * this.burstSpeed, 0f, 0f);
        }

        private void TickLeapArc(CharacterSimulationContext context, ref Vector3 velocity)
        {
            context.SuppressLocomotion = true;
            context.SuppressGravity = true;
            context.LockFacing = true;

            var deltaX = this.arcTargetX - this.arcStartPosition.x;
            if (Mathf.Abs(deltaX) > 0.001f)
            {
                context.FacingSign = deltaX > 0f ? 1 : -1;
            }

            if (this.arcUngroundPending)
            {
                context.UngroundRequested = true;
                this.arcUngroundPending = false;
            }

            var dt = Mathf.Max(0.0001f, context.DeltaTime);
            this.arcElapsed = Mathf.Min(this.arcDuration, this.arcElapsed + dt);
            var t = Mathf.Clamp01(this.arcElapsed / this.arcDuration);

            var currentPos = this.motor != null ? this.motor.TransientPosition : this.transform.position;
            var desiredX = Mathf.SmoothStep(this.arcStartPosition.x, this.arcTargetX, t);
            var desiredY = this.arcStartPosition.y + Mathf.Sin(t * Mathf.PI) * this.arcJumpHeight;
            var desiredPos = new Vector3(desiredX, desiredY, this.arcStartPosition.z);

            velocity = new Vector3(
                (desiredPos.x - currentPos.x) / dt,
                (desiredPos.y - currentPos.y) / dt,
                0f);

            if (this.arcElapsed >= this.arcDuration)
            {
                this.activeMode = MotionMode.None;
            }
        }
    }
}
