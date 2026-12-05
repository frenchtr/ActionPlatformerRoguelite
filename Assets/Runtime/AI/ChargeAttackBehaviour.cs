using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Telegraphed lane rush powered by <see cref="AIMotionModule"/> that stops cleanly on KCC wall impacts.
    /// </summary>
    public sealed class ChargeAttackBehaviour : AICombatBehaviourBase
    {
        [Header("Charge Tuning")]
        [SerializeField]
        private float telegraphDuration = 1f;

        [SerializeField]
        private float chargeSpeed = 24f;

        [SerializeField]
        private float chargeDistance = 14f;

        [SerializeField]
        private float recoveryDuration = 0.8f;

        [SerializeField]
        private float damage = 18f;

        [SerializeField]
        private Vector3 hitboxSize = new(2.2f, 1.8f, 1.2f);

        [SerializeField]
        private Vector3 hitboxOffset = new(0f, 1f, 0f);

        [SerializeField]
        private bool usePhaseDistanceScale = true;

        private float activeChargeDistance;
        private float activeChargeDuration;

        protected override CombatMoveId MoveId => CombatMoveId.ChargeAttack;

        protected override AttackIndicatorOrigin IndicatorGrowthOrigin =>
            AttackIndicatorGrowth.FromHorizontalFacing(this.FacingSign);

        public override bool Begin()
        {
            if (!this.CanRun)
            {
                return false;
            }

            this.FaceTarget();

            var distScale = this.usePhaseDistanceScale && this.phaseProfile != null
                ? this.phaseProfile.ChargeDistanceScale
                : 1f;
            this.activeChargeDistance = Mathf.Max(1f, this.chargeDistance * distScale);
            this.activeChargeDuration = this.activeChargeDistance / Mathf.Max(1f, this.chargeSpeed);

            this.BeginScheduledAttack(
                this.telegraphDuration * this.TempoScale,
                this.activeChargeDuration,
                this.recoveryDuration * this.TempoScale);

            this.ShowChargeTelegraph(isInitial: true);
            return true;
        }

        protected override void OnTelegraphTick(float deltaTime, bool canTrackPlayer)
        {
            if (canTrackPlayer && this.FaceTarget())
            {
                this.ShowChargeTelegraph(isInitial: false);
            }
        }

        protected override void OnActiveEnter()
        {
            this.motionModule?.StartHorizontalBurst(
                this.FacingSign,
                this.chargeSpeed,
                this.activeChargeDuration,
                stopOnWall: true);

            this.attackFeedback?.ShowActive(
                this.transform.position + this.hitboxOffset,
                this.hitboxSize,
                CombatMoveId.ChargeAttack);
        }

        protected override void OnActiveTick(float deltaTime)
        {
            var center = this.transform.position + this.hitboxOffset;
            this.ApplyDamageBox(center, this.hitboxSize, this.damage * this.DamageScale);

            if (this.motionModule != null && this.motionModule.HitWallDuringBurst)
            {
                this.attackFeedback?.HideActive();
                return;
            }

            this.attackFeedback?.ShowActive(center, this.hitboxSize, CombatMoveId.ChargeAttack);
            this.attackFeedback?.TickChargeTrail(center, this.hitboxSize);
        }

        protected override void OnRecoveryEnter()
        {
            this.motionModule?.CancelMotion();
        }

        private void ShowChargeTelegraph(bool isInitial)
        {
            var mid = this.transform.position
                + (Vector3.right * this.FacingSign * (this.activeChargeDistance * 0.5f))
                + this.hitboxOffset;
            var size = new Vector3(this.activeChargeDistance, this.hitboxSize.y, this.hitboxSize.z);
            if (isInitial)
            {
                this.ShowTelegraph(mid, size);
            }
            else
            {
                this.UpdateTelegraphLayout(mid, size);
            }
        }
    }
}
