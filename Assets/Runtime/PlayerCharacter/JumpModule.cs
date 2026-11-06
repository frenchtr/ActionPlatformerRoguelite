using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public class JumpModule : CharacterModule
    {
        public float JumpSpeed = 12f;
        public float AirJumpSpeed = 12f;
        public float WallJumpUpSpeed = 12f;
        public float WallJumpPushSpeed = 10f;
        public int MaxAirJumps = 1;
        public float CoyoteTime = 0.1f;
        public float BufferTime = 0.1f;
        public float JumpCutMultiplier = 0.5f;

        public override int Priority => 20;

        private float timeSinceJumpRequested = Mathf.Infinity;

        private float timeSinceAbleToJump;

        private bool jumpRequested;

        private bool jumpConsumed;

        private bool jumpedThisFrame;

        private bool cutApplied;

        private int airJumpsRemaining;

        private bool jumpActiveForCut;

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            if (!context.Command.JumpDown)
            {
                return;
            }

            this.jumpRequested = true;
            this.timeSinceJumpRequested = 0f;
        }

        public override void ContributeVelocity(CharacterSimulationContext context, ref Vector3 velocity)
        {
            this.jumpedThisFrame = false;
            this.timeSinceJumpRequested += context.DeltaTime;

            if (!context.SuppressLocomotion && this.jumpRequested)
            {
                if (context.Motor.CanWallJump)
                {
                    this.PerformWallJump(context, ref velocity);
                }
                else if (!this.jumpConsumed && this.CanGroundJump(context))
                {
                    this.PerformGroundJump(context, ref velocity);
                }
                else if (this.airJumpsRemaining > 0)
                {
                    this.PerformAirJump(context, ref velocity);
                }
            }

            if (this.jumpActiveForCut && !this.cutApplied && !context.Command.JumpHeld && velocity.y > 0f)
            {
                velocity.y *= this.JumpCutMultiplier;
                this.cutApplied = true;
            }
        }

        public override void AfterUpdate(CharacterSimulationContext context)
        {
            if (this.jumpRequested && this.timeSinceJumpRequested > this.BufferTime)
            {
                this.jumpRequested = false;
            }

            if (context.Motor.IsStableOnGround)
            {
                if (!this.jumpedThisFrame)
                {
                    this.jumpConsumed = false;
                    this.cutApplied = false;
                    this.jumpActiveForCut = false;
                    this.airJumpsRemaining = this.MaxAirJumps;
                }

                this.timeSinceAbleToJump = 0f;
            }
            else
            {
                this.timeSinceAbleToJump += context.DeltaTime;
            }
        }

        private bool CanGroundJump(CharacterSimulationContext context)
        {
            return context.Motor.IsStableOnGround || this.timeSinceAbleToJump <= this.CoyoteTime;
        }

        private void PerformWallJump(CharacterSimulationContext context, ref Vector3 velocity)
        {
            context.UngroundRequested = true;
            velocity.y = this.WallJumpUpSpeed;

            var pushSign = context.Motor.WallNormal.x >= 0f ? 1f : -1f;
            velocity.x = pushSign * this.WallJumpPushSpeed;
            context.FacingSign = pushSign >= 0f ? 1 : -1;
            context.LockFacing = true;

            this.jumpRequested = false;
            this.jumpConsumed = true;
            this.jumpedThisFrame = true;
            this.cutApplied = false;
            this.jumpActiveForCut = true;
            this.airJumpsRemaining = this.MaxAirJumps;
        }

        private void PerformGroundJump(CharacterSimulationContext context, ref Vector3 velocity)
        {
            context.UngroundRequested = true;
            velocity.y = this.JumpSpeed;
            this.jumpRequested = false;
            this.jumpConsumed = true;
            this.jumpedThisFrame = true;
            this.cutApplied = false;
            this.jumpActiveForCut = true;
        }

        private void PerformAirJump(CharacterSimulationContext context, ref Vector3 velocity)
        {
            context.UngroundRequested = true;
            velocity.y = this.AirJumpSpeed;
            this.jumpRequested = false;
            this.jumpConsumed = true;
            this.airJumpsRemaining--;
            this.jumpedThisFrame = true;
            this.cutApplied = false;
            this.jumpActiveForCut = true;
        }
    }
}
