using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    public enum BossAttackPhase
    {
        Idle = 0,
        Telegraph = 1,
        Active = 2,
        Recovery = 3,
    }

    /// <summary>
    /// Pure timer for one telegraphed attack: idle → telegraph → active → recovery → idle.
    /// </summary>
    public sealed class BossAttackScheduler
    {
        public BossAttackPhase Phase { get; private set; } = BossAttackPhase.Idle;

        public bool JustEnteredTelegraph { get; private set; }

        public bool JustEnteredActive { get; private set; }

        public bool JustEnteredRecovery { get; private set; }

        public bool JustCompleted { get; private set; }

        public bool IsBusy => this.Phase != BossAttackPhase.Idle;

        /// <summary>
        /// Seconds left in the current phase.
        /// </summary>
        public float Remaining => this.remaining;

        private float remaining;

        public void Begin(float telegraphDuration, float activeDuration, float recoveryDuration)
        {
            this.JustEnteredTelegraph = false;
            this.JustEnteredActive = false;
            this.JustEnteredRecovery = false;
            this.JustCompleted = false;

            this.Phase = BossAttackPhase.Telegraph;
            this.remaining = Mathf.Max(0.01f, telegraphDuration);
            this.JustEnteredTelegraph = true;
            this.StoreDurations(activeDuration, recoveryDuration);
        }

        public void Tick(float deltaTime)
        {
            this.JustEnteredTelegraph = false;
            this.JustEnteredActive = false;
            this.JustEnteredRecovery = false;
            this.JustCompleted = false;

            if (this.Phase == BossAttackPhase.Idle)
            {
                return;
            }

            this.remaining -= deltaTime;
            if (this.remaining > 0f)
            {
                return;
            }

            switch (this.Phase)
            {
                case BossAttackPhase.Telegraph:
                    this.Phase = BossAttackPhase.Active;
                    this.remaining = this.activeDuration;
                    this.JustEnteredActive = true;
                    break;
                case BossAttackPhase.Active:
                    this.Phase = BossAttackPhase.Recovery;
                    this.remaining = this.recoveryDuration;
                    this.JustEnteredRecovery = true;
                    break;
                case BossAttackPhase.Recovery:
                    this.Phase = BossAttackPhase.Idle;
                    this.remaining = 0f;
                    this.JustCompleted = true;
                    break;
            }
        }

        public void Cancel()
        {
            this.Phase = BossAttackPhase.Idle;
            this.remaining = 0f;
            this.JustEnteredTelegraph = false;
            this.JustEnteredActive = false;
            this.JustEnteredRecovery = false;
            this.JustCompleted = false;
        }

        private float activeDuration = 0.2f;
        private float recoveryDuration = 0.3f;

        private void StoreDurations(float active, float recovery)
        {
            this.activeDuration = Mathf.Max(0.01f, active);
            this.recoveryDuration = Mathf.Max(0f, recovery);
        }
    }
}
