using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    public enum AttackExecutionPhase
    {
        Idle = 0,
        Telegraph = 1,
        Active = 2,
        Recovery = 3,
    }

    /// <summary>
    /// Pure timer for one telegraphed attack: idle -> telegraph -> active -> recovery -> idle.
    /// Exposes a short pre-impact defense window at the end of telegraph for parry / timed block.
    /// </summary>
    public sealed class TelegraphAttackScheduler
    {
        private float remaining;
        private float telegraphDuration = 0.01f;
        private float activeDuration = 0.2f;
        private float recoveryDuration = 0.3f;
        private float preImpactDefenseWindowDuration = 0.35f;

        public AttackExecutionPhase Phase { get; private set; } = AttackExecutionPhase.Idle;

        public bool JustEnteredTelegraph { get; private set; }

        public bool JustEnteredActive { get; private set; }

        public bool JustEnteredRecovery { get; private set; }

        public bool JustCompleted { get; private set; }

        public bool IsBusy => this.Phase != AttackExecutionPhase.Idle;

        public float Remaining => this.remaining;

        public float TelegraphDuration => this.telegraphDuration;

        public float RecoveryDuration => this.recoveryDuration;

        /// <summary>
        /// 0 at telegraph start, 1 at telegraph end / after telegraph. Idle returns 0.
        /// </summary>
        public float TelegraphProgress
        {
            get
            {
                if (this.Phase == AttackExecutionPhase.Idle)
                {
                    return 0f;
                }

                if (this.Phase != AttackExecutionPhase.Telegraph)
                {
                    return 1f;
                }

                if (this.telegraphDuration <= 0f)
                {
                    return 1f;
                }

                return 1f - Mathf.Clamp01(this.remaining / this.telegraphDuration);
            }
        }

        /// <summary>
        /// True during telegraph when remaining time is within the configured pre-impact
        /// defense window (late telegraph, just before Active/impact).
        /// </summary>
        public bool IsInPreImpactDefenseWindow =>
            this.Phase == AttackExecutionPhase.Telegraph
            && this.preImpactDefenseWindowDuration > 0f
            && this.remaining <= this.preImpactDefenseWindowDuration + DefenseWindowGrace.Extra;

        /// <summary>
        /// Seconds left in the pre-impact defense window, or 0 when outside it.
        /// </summary>
        public float RemainingPreImpactDefenseWindow =>
            this.IsInPreImpactDefenseWindow ? this.remaining : 0f;

        public void Begin(
            float telegraphDuration,
            float activeDuration,
            float recoveryDuration,
            float preImpactDefenseWindowDuration = 0.35f)
        {
            this.JustEnteredTelegraph = false;
            this.JustEnteredActive = false;
            this.JustEnteredRecovery = false;
            this.JustCompleted = false;

            this.Phase = AttackExecutionPhase.Telegraph;
            this.telegraphDuration = Mathf.Max(0.01f, telegraphDuration);
            this.remaining = this.telegraphDuration;
            this.JustEnteredTelegraph = true;
            this.activeDuration = Mathf.Max(0.01f, activeDuration);
            this.recoveryDuration = Mathf.Max(0f, recoveryDuration);
            this.preImpactDefenseWindowDuration = Mathf.Max(0f, preImpactDefenseWindowDuration);
        }

        public void Tick(float deltaTime)
        {
            this.JustEnteredTelegraph = false;
            this.JustEnteredActive = false;
            this.JustEnteredRecovery = false;
            this.JustCompleted = false;

            if (this.Phase == AttackExecutionPhase.Idle)
            {
                return;
            }

            this.remaining -= deltaTime;
            if (this.remaining > 0.0001f)
            {
                return;
            }

            this.remaining = 0f;

            switch (this.Phase)
            {
                case AttackExecutionPhase.Telegraph:
                    this.Phase = AttackExecutionPhase.Active;
                    this.remaining = this.activeDuration;
                    this.JustEnteredActive = true;
                    break;
                case AttackExecutionPhase.Active:
                    this.Phase = AttackExecutionPhase.Recovery;
                    this.remaining = this.recoveryDuration;
                    this.JustEnteredRecovery = true;
                    if (this.recoveryDuration <= 0f)
                    {
                        this.Phase = AttackExecutionPhase.Idle;
                        this.remaining = 0f;
                        this.JustCompleted = true;
                    }

                    break;
                case AttackExecutionPhase.Recovery:
                    this.Phase = AttackExecutionPhase.Idle;
                    this.remaining = 0f;
                    this.JustCompleted = true;
                    break;
            }
        }

        public void Cancel()
        {
            this.Phase = AttackExecutionPhase.Idle;
            this.remaining = 0f;
            this.telegraphDuration = 0.01f;
            this.JustEnteredTelegraph = false;
            this.JustEnteredActive = false;
            this.JustEnteredRecovery = false;
            this.JustCompleted = false;
        }
    }
}
