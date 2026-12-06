using System.Collections.Generic;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    [RequireComponent(typeof(KinematicCharacterMotor))]
    public class CharacterMovementController : MonoBehaviour, ICharacterController
    {
        [SerializeField]
        private Vector3 gravity = new(0f, -30f, 0f);

        [SerializeField]
        private KinematicCharacterMotor motor;
        [SerializeField]
        private CharacterCommandSource input;
        [SerializeField]
        private Transform meshRoot;
        [SerializeField]
        private bool ignoreOtherCharacterMotors;
        [SerializeField]
        private bool ignoreDamageableColliders;
        [SerializeField]
        private CharacterModule[] modules;

        private int facingSign = 1;
        private bool canWallJump;
        private Vector3 wallNormal;
        private bool hasWallContact;
        private Vector3 wallContactNormal;
        private bool hasQueuedTeleport;
        private Vector3 queuedTeleportPosition;

        public int FacingSign => this.facingSign;

        public CharacterCommandSource CommandSource => this.input;

        public void SetCommandSource(CharacterCommandSource source)
        {
            this.input = source;
        }

        public CharacterMotorSnapshot CaptureMotorSnapshot()
        {
            if (this.motor == null)
            {
                return default;
            }

            return this.ReadMotor();
        }

        public KinematicCharacterMotor Motor => this.motor;

        public Vector3 Gravity => this.gravity;

        public bool CanWallJump => this.canWallJump;

        public bool IgnoreOtherCharacterMotors
        {
            get => this.ignoreOtherCharacterMotors;
            set => this.ignoreOtherCharacterMotors = value;
        }

        /// <summary>
        /// Dash sets this for the duration of a dash. Movement already ignores other
        /// <see cref="IHasHealth"/> colliders, so clearing it leaves body blocking off.
        /// </summary>
        public bool IgnoreDamageableColliders
        {
            get => this.ignoreDamageableColliders;
            set => this.ignoreDamageableColliders = value;
        }

        public void SetFacingSign(int sign)
        {
            if (sign == 0)
            {
                return;
            }

            this.facingSign = sign > 0 ? 1 : -1;
            this.ApplyFacing();
        }

        public void QueueTeleport(Vector3 position)
        {
            this.hasQueuedTeleport = true;
            this.queuedTeleportPosition = position;
        }

        private void Awake()
        {
            if (this.motor == null)
            {
                this.motor = this.GetComponent<KinematicCharacterMotor>();
            }

            this.motor.CharacterController = this;
            // KCC Awake leaves InitialTickPosition at (0,0,0), which causes LateUpdate interpolation
            // to sweep newly spawned characters from world origin on their spawn frame.
            this.motor.InitialTickPosition = this.transform.position;
            this.motor.InitialTickRotation = this.transform.rotation;

            // Always rediscover modules. A serialized modules[] baked before a component
            // became a CharacterModule (e.g. AbilityCasterModule) would otherwise
            // permanently omit it.
            this.modules = this.GetComponents<CharacterModule>();
        }

        public static void Simulate(
            CharacterSimulationContext context,
            IReadOnlyList<CharacterModule> modules,
            Vector3 gravity,
            ref Vector3 velocity)
        {
            var ordered = new List<CharacterModule>();
            if (modules != null)
            {
                foreach (var module in modules)
                {
                    if (module != null && module.isActiveAndEnabled)
                    {
                        ordered.Add(module);
                    }
                }
            }

            ordered.Sort((a, b) => a.Priority.CompareTo(b.Priority));

            foreach (var module in ordered)
            {
                module.BeforeUpdate(context);
            }

            foreach (var t in ordered)
            {
                t.ContributeVelocity(context, ref velocity);
            }

            if (!context.SuppressGravity && !context.Motor.IsStableOnGround)
            {
                velocity += gravity * context.DeltaTime;
            }

            foreach (var t in ordered)
            {
                t.AfterUpdate(context);
            }
        }

        public void BeforeCharacterUpdate(float deltaTime)
        {
            if (this.hasQueuedTeleport && this.motor != null)
            {
                this.motor.SetPosition(this.queuedTeleportPosition);
                this.hasQueuedTeleport = false;
            }
        }

        public void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
        {
            currentRotation = Quaternion.identity;
        }

        public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
        {
            var command = this.input != null && this.input.isActiveAndEnabled ? this.input.Consume() : default;
            var context = new CharacterSimulationContext
            {
                Command = command,
                Motor = this.ReadMotor(),
                DeltaTime = deltaTime,
                FacingSign = this.facingSign,
            };

            Simulate(context, this.modules, this.gravity, ref currentVelocity);

            this.canWallJump = false;
            this.hasWallContact = false;

            if (context.UngroundRequested)
            {
                this.motor.ForceUnground();
            }

            if (!context.LockFacing && Mathf.Abs(command.MoveX) > 0.01f)
            {
                context.FacingSign = command.MoveX > 0f ? 1 : -1;
            }

            if (context.FacingSign != 0)
            {
                this.facingSign = context.FacingSign;
            }

            this.ApplyFacing();
        }

        public void PostGroundingUpdate(float deltaTime)
        {
        }

        public void AfterCharacterUpdate(float deltaTime)
        {
        }

        public bool IsColliderValidForCollisions(Collider coll)
        {
            if (coll == null)
            {
                return true;
            }

            // KCC already drops this motor's own capsule. Other character bodies,
            // including health colliders with no motor, never block movement.
            if (coll.GetComponentInParent<KinematicCharacterMotor>() != null)
            {
                return false;
            }

            if (coll.GetComponentInParent<IHasHealth>() != null)
            {
                return false;
            }

            return true;
        }

        public void OnGroundHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport)
        {
        }

        public void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport)
        {
            if (!hitStabilityReport.IsStable && Mathf.Abs(hitNormal.x) > 0.5f)
            {
                this.hasWallContact = true;
                this.wallContactNormal = hitNormal;
            }

            if (this.motor.GroundingStatus.IsStableOnGround || hitStabilityReport.IsStable)
            {
                return;
            }

            this.canWallJump = true;
            this.wallNormal = hitNormal;
        }

        public void ProcessHitStabilityReport(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, Vector3 atCharacterPosition, Quaternion atCharacterRotation, ref HitStabilityReport hitStabilityReport)
        {
        }

        public void OnDiscreteCollisionDetected(Collider hitCollider)
        {
        }

        private CharacterMotorSnapshot ReadMotor()
        {
            var grounding = this.motor.GroundingStatus;
            return new CharacterMotorSnapshot
            {
                IsStableOnGround = grounding.IsStableOnGround,
                FoundAnyGround = grounding.FoundAnyGround,
                CharacterUp = this.motor.CharacterUp,
                GroundNormal = grounding.GroundNormal,
                CanWallJump = this.canWallJump,
                WallNormal = this.wallNormal,
                HasWallContact = this.hasWallContact,
                WallContactNormal = this.wallContactNormal,
            };
        }

        private void ApplyFacing()
        {
            if (this.meshRoot == null)
            {
                return;
            }

            var scale = this.meshRoot.localScale;
            var magnitude = Mathf.Abs(scale.x);
            if (magnitude < 0.0001f)
            {
                magnitude = 1f;
            }

            scale.x = this.facingSign * magnitude;
            this.meshRoot.localScale = scale;
        }
    }
}
