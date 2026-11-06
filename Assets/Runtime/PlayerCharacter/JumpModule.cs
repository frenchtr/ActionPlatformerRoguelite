using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public class JumpModule : CharacterModule
    {
        public float JumpSpeed = 12f;
        public float CoyoteTime = 0.1f;
        public float BufferTime = 0.1f;
        public float JumpCutMultiplier = 0.5f;

        public override int Priority => 20;

        float timeSinceJumpRequested = Mathf.Infinity;
        float timeSinceAbleToJump;
        bool jumpRequested;
        bool jumpConsumed;
        bool jumpedThisFrame;
        bool cutApplied;

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            if (!context.Command.JumpDown)
                return;

            this.jumpRequested = true;
            this.timeSinceJumpRequested = 0f;
        }

        public override void ContributeVelocity(CharacterSimulationContext context, ref Vector3 velocity)
        {
            this.jumpedThisFrame = false;
            this.timeSinceJumpRequested += context.DeltaTime;

            if (!context.SuppressLocomotion && this.jumpRequested && !this.jumpConsumed && this.CanJump(context))
            {
                context.UngroundRequested = true;
                velocity.y = this.JumpSpeed;
                this.jumpRequested = false;
                this.jumpConsumed = true;
                this.jumpedThisFrame = true;
                this.cutApplied = false;
            }

            if (this.jumpConsumed && !this.cutApplied && !context.Command.JumpHeld && velocity.y > 0f)
            {
                velocity.y *= this.JumpCutMultiplier;
                this.cutApplied = true;
            }
        }

        public override void AfterUpdate(CharacterSimulationContext context)
        {
            if (this.jumpRequested && this.timeSinceJumpRequested > this.BufferTime)
                this.jumpRequested = false;

            if (context.Motor.IsStableOnGround)
            {
                if (!this.jumpedThisFrame)
                {
                    this.jumpConsumed = false;
                    this.cutApplied = false;
                }

                this.timeSinceAbleToJump = 0f;
            }
            else
            {
                this.timeSinceAbleToJump += context.DeltaTime;
            }
        }

        bool CanJump(CharacterSimulationContext context)
        {
            return context.Motor.IsStableOnGround || this.timeSinceAbleToJump <= this.CoyoteTime;
        }
    }
}
