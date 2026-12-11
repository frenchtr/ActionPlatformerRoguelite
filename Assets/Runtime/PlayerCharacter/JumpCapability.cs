using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public sealed class JumpCapability : ICharacterCapability
    {
        private readonly JumpModule module;

        private float timeSinceJumpRequested = Mathf.Infinity;
        private float timeSinceAbleToJump;
        private bool jumpRequested;
        private bool jumpConsumed;
        private bool jumpedThisFrame;
        private bool cutApplied;
        private int airJumpsRemaining;
        private bool jumpActiveForCut;

        public JumpCapability(JumpModule module)
        {
            this.module = module;
            this.airJumpsRemaining = module.MaxAirJumps;
        }

        public void Tick(CharacterSimulationContext context, ref Vector3 velocity)
        {
            this.jumpedThisFrame = false;

            if (context.Command.JumpDown)
            {
                this.jumpRequested = true;
                this.timeSinceJumpRequested = 0f;
            }

            this.timeSinceJumpRequested += context.DeltaTime;

            var inDash = context.StateMachine != null && context.StateMachine.IsIn<DashState>();
            if (!inDash && !context.SuppressLocomotion && this.jumpRequested && !context.JumpImpulse.HasValue)
            {
                if (this.module.AllowWallJump && !this.module.SuppressWallJump && context.Motor.CanWallJump)
                {
                    this.RequestWallJump(context);
                }
                else if (!this.jumpConsumed && this.CanGroundJump(context))
                {
                    this.RequestGroundJump(context);
                }
                else if (this.module.AllowAirJump && this.airJumpsRemaining > 0 && !context.Motor.IsStableOnGround)
                {
                    this.RequestAirJump(context);
                }
            }

            if (!inDash
                && this.jumpActiveForCut
                && !this.cutApplied
                && !context.Command.JumpHeld
                && velocity.y > 0f)
            {
                velocity.y *= this.module.JumpCutMultiplier;
                this.cutApplied = true;
            }

            if (this.jumpRequested && this.timeSinceJumpRequested > this.module.BufferTime)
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
                    this.airJumpsRemaining = this.module.MaxAirJumps;
                }

                this.timeSinceAbleToJump = 0f;
            }
            else
            {
                this.timeSinceAbleToJump += context.DeltaTime;
            }

            this.module.TickLandingAudio(context.Motor.IsStableOnGround, this.jumpedThisFrame);
        }

        private bool CanGroundJump(CharacterSimulationContext context)
        {
            return context.Motor.IsStableOnGround || this.timeSinceAbleToJump <= this.module.CoyoteTime;
        }

        private void RequestWallJump(CharacterSimulationContext context)
        {
            var pushSign = context.Motor.WallNormal.x >= 0f ? 1f : -1f;
            context.JumpImpulse = new Vector3(
                pushSign * this.module.WallJumpPushSpeed,
                this.module.WallJumpUpSpeed,
                0f);
            context.FacingSign = pushSign >= 0f ? 1 : -1;
            context.LockFacing = true;
            this.MarkJumpConsumed(resetAirJumps: true);
            this.module.PlayWallJumpCue();
        }

        private void RequestGroundJump(CharacterSimulationContext context)
        {
            context.JumpImpulse = new Vector3(0f, this.module.JumpSpeed, 0f);
            this.MarkJumpConsumed(resetAirJumps: false);
            this.module.PlayJumpCue();
        }

        private void RequestAirJump(CharacterSimulationContext context)
        {
            context.JumpImpulse = new Vector3(0f, this.module.AirJumpSpeed, 0f);
            this.airJumpsRemaining--;
            this.MarkJumpConsumed(resetAirJumps: false);
            this.module.PlayJumpCue();
        }

        private void MarkJumpConsumed(bool resetAirJumps)
        {
            this.jumpRequested = false;
            this.jumpConsumed = true;
            this.jumpedThisFrame = true;
            this.cutApplied = false;
            this.jumpActiveForCut = true;
            if (resetAirJumps)
            {
                this.airJumpsRemaining = this.module.MaxAirJumps;
            }
        }
    }
}
