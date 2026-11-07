using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public class DashModule : CharacterModule
    {
        public float DashSpeed = 18f;
        public float Duration = 0.12f;
        public float Cooldown = 0.35f;

        public bool IsDashing { get; private set; }

        private float cooldownRemaining;
        private bool airDashAvailable = true;
        private DashState dashState;

        public override void Register(CharacterStateMachine machine)
        {
            this.dashState = new DashState(this);
            machine.Locomotion?.SetDash(this.dashState);
            machine.AddCapability(new DashReadinessCapability(this));
        }

        public bool CanStartDash(CharacterSimulationContext context)
        {
            if (this.IsDashing || this.cooldownRemaining > 0f)
            {
                return false;
            }

            return context.Motor.IsStableOnGround || this.airDashAvailable;
        }

        public void TickReadiness(CharacterSimulationContext context)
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

        public void NotifyDashStarted(CharacterSimulationContext context)
        {
            this.IsDashing = true;
            if (!context.Motor.IsStableOnGround)
            {
                this.airDashAvailable = false;
            }
        }

        public void NotifyDashEnded()
        {
            this.IsDashing = false;
            this.cooldownRemaining = this.Cooldown;
        }
    }
}
