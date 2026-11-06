using System.Collections.Generic;
using KinematicCharacterController;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    [RequireComponent(typeof(KinematicCharacterMotor))]
    public class PlayerCharacterController : MonoBehaviour, ICharacterController
    {
        public Vector3 Gravity = new Vector3(0f, -30f, 0f);
        public float PlaneZ;

        [SerializeField] KinematicCharacterMotor motor;
        [SerializeField] PlayerCharacterInput input;
        [SerializeField] Transform meshRoot;
        [SerializeField] CharacterModule[] modules;

        int facingSign = 1;

        void Awake()
        {
            if (this.motor == null)
                this.motor = this.GetComponent<KinematicCharacterMotor>();

            this.motor.CharacterController = this;

            if (this.modules == null || this.modules.Length == 0)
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
                for (var i = 0; i < modules.Count; i++)
                {
                    var module = modules[i];
                    if (module != null && module.isActiveAndEnabled)
                        ordered.Add(module);
                }
            }

            ordered.Sort((a, b) => a.Priority.CompareTo(b.Priority));

            for (var i = 0; i < ordered.Count; i++)
                ordered[i].BeforeUpdate(context);

            for (var i = 0; i < ordered.Count; i++)
                ordered[i].ContributeVelocity(context, ref velocity);

            if (!context.SuppressGravity && !context.Motor.IsStableOnGround)
                velocity += gravity * context.DeltaTime;

            velocity.z = 0f;

            for (var i = 0; i < ordered.Count; i++)
                ordered[i].AfterUpdate(context);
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
            };

            Simulate(context, this.modules, this.Gravity, ref currentVelocity);

            if (context.UngroundRequested)
                this.motor.ForceUnground();

            if (!context.LockFacing && Mathf.Abs(command.MoveX) > 0.01f)
                context.FacingSign = command.MoveX > 0f ? 1 : -1;

            if (context.FacingSign != 0)
                this.facingSign = context.FacingSign;

            this.ApplyFacing();
        }

        public void PostGroundingUpdate(float deltaTime)
        {
        }

        public void AfterCharacterUpdate(float deltaTime)
        {
            var position = this.motor.TransientPosition;
            if (Mathf.Approximately(position.z, this.PlaneZ))
                return;

            this.motor.SetPosition(new Vector3(position.x, position.y, this.PlaneZ));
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
        }

        public void ProcessHitStabilityReport(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, Vector3 atCharacterPosition, Quaternion atCharacterRotation, ref HitStabilityReport hitStabilityReport)
        {
        }

        public void OnDiscreteCollisionDetected(Collider hitCollider)
        {
        }

        CharacterMotorSnapshot ReadMotor()
        {
            var grounding = this.motor.GroundingStatus;
            return new CharacterMotorSnapshot
            {
                IsStableOnGround = grounding.IsStableOnGround,
                FoundAnyGround = grounding.FoundAnyGround,
                CharacterUp = this.motor.CharacterUp,
                GroundNormal = grounding.GroundNormal,
            };
        }

        void ApplyFacing()
        {
            if (this.meshRoot == null)
                return;

            var scale = this.meshRoot.localScale;
            var magnitude = Mathf.Abs(scale.x);
            if (magnitude < 0.0001f)
                magnitude = 1f;

            scale.x = this.facingSign * magnitude;
            this.meshRoot.localScale = scale;
        }
    }
}
