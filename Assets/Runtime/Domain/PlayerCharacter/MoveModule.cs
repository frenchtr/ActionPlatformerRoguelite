using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter
{
    public class MoveModule : CharacterModule, IHasMoveSpeed
    {
        public float MaxStableSpeed = 12f;
        public float StableMovementSharpness = 15f;
        public float AirAcceleration = 40f;

        private Stat moveSpeedStat;

        public override int Priority => 10;

        public IStat MoveSpeed => this.EnsureMoveSpeed();

        private void Awake()
        {
            this.EnsureMoveSpeed();
        }

        private Stat EnsureMoveSpeed()
        {
            if (this.moveSpeedStat == null)
            {
                this.moveSpeedStat = new Stat
                {
                    Base = this.MaxStableSpeed,
                };
            }

            return this.moveSpeedStat;
        }

        private void OnValidate()
        {
            if (this.moveSpeedStat != null)
            {
                this.moveSpeedStat.Base = this.MaxStableSpeed;
            }
        }

        public override void ContributeVelocity(CharacterSimulationContext context, ref Vector3 velocity)
        {
            if (context.SuppressLocomotion)
            {
                return;
            }

            if (context.Motor.IsStableOnGround)
            {
                this.ApplyGroundMovement(context, ref velocity);
            }
            else
            {
                this.ApplyAirMovement(context, ref velocity);
            }
        }

        private void ApplyGroundMovement(CharacterSimulationContext context, ref Vector3 velocity)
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

            var speed = this.GetEffectiveMaxStableSpeed();
            var targetVelocity = slopeDirection * (context.Command.MoveX * speed);
            var groundedVelocity = Vector3.ProjectOnPlane(velocity, normal);
            var blend = 1f - Mathf.Exp(-this.StableMovementSharpness * context.DeltaTime);
            velocity = Vector3.Lerp(groundedVelocity, targetVelocity, blend);
        }

        private void ApplyAirMovement(CharacterSimulationContext context, ref Vector3 velocity)
        {
            var moveX = context.Command.MoveX;
            if (Mathf.Abs(moveX) <= 0.0001f)
            {
                return;
            }

            var added = moveX * this.AirAcceleration * context.DeltaTime;
            var newX = velocity.x + added;
            var cap = this.GetEffectiveMaxStableSpeed();

            if (Mathf.Abs(velocity.x) < cap || added * velocity.x < 0f)
            {
                if (Mathf.Abs(velocity.x) < cap)
                {
                    newX = Mathf.Clamp(newX, -cap, cap);
                }

                velocity.x = newX;
            }
        }

        private float GetEffectiveMaxStableSpeed()
        {
            return this.moveSpeedStat != null ? this.moveSpeedStat.Value : this.MaxStableSpeed;
        }
    }
}
