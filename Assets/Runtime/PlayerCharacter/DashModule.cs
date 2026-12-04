using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public class DashModule : CharacterModule
    {
        public float DashSpeed = 18f;
        public float Duration = 0.12f;
        public float Cooldown = 0.35f;

        [SerializeField]
        private ScriptableAudioService audioService;

        [SerializeField]
        private SoundCue dashCue;

        public override int Priority => 0;

        public bool IsDashing { get; private set; }

        private float timeRemaining;

        private float cooldownRemaining;

        private int dashDirection = 1;

        private bool airDashAvailable = true;

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            if (context.Motor.IsStableOnGround)
            {
                this.airDashAvailable = true;
            }

            if (this.cooldownRemaining > 0f)
            {
                this.cooldownRemaining = Mathf.Max(0f, this.cooldownRemaining - context.DeltaTime);
            }
        }

        public override void ContributeVelocity(CharacterSimulationContext context, ref Vector3 velocity)
        {
            if (!this.IsDashing && context.Command.DashDown && this.cooldownRemaining <= 0f && this.CanDash(context))
            {
                this.BeginDash(context);
            }

            if (!this.IsDashing)
            {
                return;
            }

            context.SuppressLocomotion = true;
            context.SuppressGravity = true;
            context.LockFacing = true;
            context.FacingSign = this.dashDirection;
            velocity.x = this.dashDirection * this.DashSpeed;
            velocity.y = 0f;
        }

        public override void AfterUpdate(CharacterSimulationContext context)
        {
            if (!this.IsDashing)
            {
                return;
            }

            this.timeRemaining -= context.DeltaTime;
            if (this.timeRemaining > 0f)
            {
                return;
            }

            this.IsDashing = false;
            this.cooldownRemaining = this.Cooldown;
        }

        private bool CanDash(CharacterSimulationContext context)
        {
            return context.Motor.IsStableOnGround || this.airDashAvailable;
        }

        private void BeginDash(CharacterSimulationContext context)
        {
            this.dashDirection = ResolveDirection(context);
            this.IsDashing = true;
            this.timeRemaining = this.Duration;
            this.audioService?.Play(this.dashCue);

            if (!context.Motor.IsStableOnGround)
            {
                this.airDashAvailable = false;
            }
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
