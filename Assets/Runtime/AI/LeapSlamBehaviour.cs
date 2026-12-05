using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Telegraphs a landing zone, launches along a KCC parabolic arc via <see cref="AIMotionModule"/>,
    /// and detonates a shockwave on touchdown.
    /// </summary>
    public sealed class LeapSlamBehaviour : AICombatBehaviourBase
    {
        [Header("Leap Slam Tuning")]
        [SerializeField]
        private float telegraphDuration = 0.9f;

        [SerializeField]
        private float airDuration = 0.55f;

        [SerializeField]
        private float recoveryDuration = 0.9f;

        [SerializeField]
        private float jumpHeight = 3.5f;

        [SerializeField]
        private float damage = 22f;

        [SerializeField]
        private Vector3 landingHitboxSize = new(5f, 1.4f, 1.5f);

        [SerializeField]
        private float slamHeight = 0.6f;

        [SerializeField]
        private bool usePhaseJumpCount = true;

        [SerializeField]
        private float chainRecoveryScale = 0.5f;

        private Vector3 slamCenter;
        private int currentJumpIndex;
        private int totalJumps;

        protected override CombatMoveId MoveId => CombatMoveId.LeapSlam;

        protected override bool HideTelegraphOnActiveEnter => false;

        public override bool Begin()
        {
            if (!this.CanRun)
            {
                return false;
            }

            this.totalJumps = this.usePhaseJumpCount && this.phaseProfile != null
                ? this.phaseProfile.JumpSlams
                : 1;
            this.currentJumpIndex = 0;

            this.StartCurrentJump();
            return true;
        }

        private void StartCurrentJump()
        {
            this.FaceTarget();
            var target = this.PlayerTarget;
            var targetX = target != null ? target.position.x : this.transform.position.x;
            this.slamCenter = this.ComputeLandingCenter(targetX);

            var isLast = this.currentJumpIndex >= this.totalJumps - 1;
            var telegraphScale = this.currentJumpIndex == 0 ? 1f : 0.65f;
            var recoveryScale = isLast ? 1f : this.chainRecoveryScale;

            this.BeginScheduledAttack(
                this.telegraphDuration * telegraphScale * this.TempoScale,
                this.airDuration,
                this.recoveryDuration * recoveryScale * this.TempoScale);

            this.ShowTelegraph(this.slamCenter, this.landingHitboxSize);
        }

        protected override void OnTelegraphTick(float deltaTime, bool canTrackPlayer)
        {
            if (!canTrackPlayer)
            {
                return;
            }

            var target = this.PlayerTarget;
            if (target != null)
            {
                this.slamCenter = this.ComputeLandingCenter(target.position.x);
                this.ActiveAttackIndicator?.MoveTo(this.slamCenter);
            }
        }

        protected override void OnActiveEnter()
        {
            this.motionModule?.StartLeapArc(this.slamCenter.x, this.jumpHeight, this.airDuration);
        }

        protected override void OnRecoveryEnter()
        {
            this.telegraphVisual?.PlayImpactAndHide();
            this.ActiveAttackIndicator = null;
            this.motionModule?.CancelMotion();
            this.hitTargetsThisSwing.Clear();
            this.ApplyDamageBox(this.slamCenter, this.landingHitboxSize, this.damage * this.DamageScale);
            this.attackFeedback?.ShowActive(this.slamCenter, this.landingHitboxSize, CombatMoveId.LeapSlam);
        }

        protected override void OnCompleted()
        {
            this.currentJumpIndex++;
            if (this.currentJumpIndex < this.totalJumps)
            {
                this.StartCurrentJump();
            }
        }

        protected override void OnCancelled()
        {
            this.currentJumpIndex = 0;
            this.totalJumps = 0;
        }

        private Vector3 ComputeLandingCenter(float x)
        {
            if (this.arenaBoundsSensor != null)
            {
                x = Mathf.Clamp(x, this.arenaBoundsSensor.ArenaMinX, this.arenaBoundsSensor.ArenaMaxX);
            }

            return new Vector3(x, this.transform.position.y + this.slamHeight, this.transform.position.z);
        }
    }
}
