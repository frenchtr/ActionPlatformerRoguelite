using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public sealed class MoveHelper
    {
        public float MaxStableSpeed = 8f;
        public float StableMovementSharpness = 15f;
        public float AirAcceleration = 40f;

        public void ApplyGroundMovement(CharacterSimulationContext context, ref Vector3 velocity)
        {
            var normal = context.Motor.GroundNormal;
            if (normal.sqrMagnitude < 0.0001f)
            {
                normal = Vector3.up;
            }

            var slopeDirection = Vector3.Cross(Vector3.forward, normal);
            if (slopeDirection.sqrMagnitude < 0.0001f)
            {
                slopeDirection = Vector3.right;
            }
            else
            {
                slopeDirection.Normalize();
            }

            if (Vector3.Dot(slopeDirection, Vector3.right) < 0f)
            {
                slopeDirection = -slopeDirection;
            }

            var targetVelocity = slopeDirection * (context.Command.MoveX * this.MaxStableSpeed);
            var groundedVelocity = Vector3.ProjectOnPlane(velocity, normal);
            var blend = 1f - Mathf.Exp(-this.StableMovementSharpness * context.DeltaTime);
            velocity = Vector3.Lerp(groundedVelocity, targetVelocity, blend);
        }

        public void ApplyAirMovement(CharacterSimulationContext context, ref Vector3 velocity)
        {
            var moveX = context.Command.MoveX;
            if (Mathf.Abs(moveX) <= 0.0001f)
            {
                return;
            }

            var added = moveX * this.AirAcceleration * context.DeltaTime;
            var newX = velocity.x + added;
            var cap = this.MaxStableSpeed;

            if (Mathf.Abs(velocity.x) < cap || added * velocity.x < 0f)
            {
                if (Mathf.Abs(velocity.x) < cap)
                {
                    newX = Mathf.Clamp(newX, -cap, cap);
                }

                velocity.x = newX;
            }
        }

        public void TryApplyJumpImpulse(CharacterSimulationContext context, ref Vector3 velocity)
        {
            if (!context.JumpImpulse.HasValue)
            {
                return;
            }

            var impulse = context.JumpImpulse.Value;
            velocity.x = impulse.x != 0f ? impulse.x : velocity.x;
            velocity.y = impulse.y;
            context.JumpImpulse = null;
            context.JumpApplied = true;
            context.UngroundRequested = true;
        }
    }
}
