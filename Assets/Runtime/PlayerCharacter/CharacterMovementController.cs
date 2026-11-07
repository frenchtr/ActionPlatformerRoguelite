using KinematicCharacterController;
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
        private PlayerCharacterInput input;
        [SerializeField]
        private Transform meshRoot;
        [SerializeField]
        private CharacterModule[] modules;

        private readonly CharacterStateMachine stateMachine = new();

        private int facingSign = 1;
        private bool canWallJump;
        private Vector3 wallNormal;
        private bool machineStarted;

        private void Awake()
        {
            if (this.motor == null)
            {
                this.motor = this.GetComponent<KinematicCharacterMotor>();
            }

            this.motor.CharacterController = this;

            if (this.modules == null || this.modules.Length == 0)
            {
                this.modules = this.GetComponents<CharacterModule>();
            }

            this.RegisterModules();
        }

        private void RegisterModules()
        {
            // Locomotion must register first so other modules can attach dash / capabilities.
            for (var i = 0; i < this.modules.Length; i++)
            {
                var module = this.modules[i];
                if (module is LocomotionModule && module.isActiveAndEnabled)
                {
                    module.Register(this.stateMachine);
                }
            }

            for (var i = 0; i < this.modules.Length; i++)
            {
                var module = this.modules[i];
                if (module == null || !module.isActiveAndEnabled || module is LocomotionModule)
                {
                    continue;
                }

                module.Register(this.stateMachine);
            }
        }

        public static void Simulate(
            CharacterSimulationContext context,
            CharacterStateMachine stateMachine,
            Vector3 gravity,
            ref Vector3 velocity)
        {
            context.ApplyGravity = false;
            context.StateMachine = stateMachine;
            stateMachine.Tick(context, ref velocity);

            if (context.ApplyGravity)
            {
                velocity += gravity * context.DeltaTime;
            }
        }

        public void BeforeCharacterUpdate(float deltaTime)
        {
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
                StateMachine = this.stateMachine,
            };

            if (!this.machineStarted)
            {
                this.stateMachine.Start(context);
                this.machineStarted = true;
            }

            Simulate(context, this.stateMachine, this.gravity, ref currentVelocity);

            this.canWallJump = false;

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
            return true;
        }

        public void OnGroundHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport)
        {
        }

        public void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport)
        {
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
