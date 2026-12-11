using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public sealed class DashState : CharacterState
    {
        private readonly DashModule module;

        private float timeRemaining;
        private int dashDirection = 1;
        private bool holdingForClearance;

        public DashState(DashModule module)
        {
            this.module = module;
        }

        public bool IsFinished => this.timeRemaining <= 0f && !this.holdingForClearance;

        public bool CanEnter(CharacterSimulationContext context)
        {
            return this.module.CanStartDash(context);
        }

        public override void Enter(CharacterSimulationContext context)
        {
            this.dashDirection = ResolveDirection(context);
            this.timeRemaining = this.module.Duration;
            this.holdingForClearance = false;
            this.module.NotifyDashStarted(context);
            context.DashRequested = false;
            context.LockFacing = true;
            context.FacingSign = this.dashDirection;
            context.JumpImpulse = null;
        }

        public override void Update(CharacterSimulationContext context, ref Vector3 velocity)
        {
            context.LockFacing = true;
            context.FacingSign = this.dashDirection;
            context.JumpImpulse = null;
            velocity.x = this.dashDirection * this.module.DashSpeed;
            velocity.y = 0f;
            this.timeRemaining -= context.DeltaTime;
            this.holdingForClearance = this.timeRemaining <= 0f
                && this.module.HoldForExitClearance(context.DeltaTime);
        }

        public override void Exit(CharacterSimulationContext context)
        {
            this.module.NotifyDashEnded();
            this.timeRemaining = 0f;
        }

        private static int ResolveDirection(CharacterSimulationContext context)
        {
            if (Mathf.Abs(context.Command.MoveX) > 0.01f)
            {
                return context.Command.MoveX > 0f ? 1 : -1;
            }

            return context.FacingSign < 0 ? -1 : 1;
        }
    }
}
