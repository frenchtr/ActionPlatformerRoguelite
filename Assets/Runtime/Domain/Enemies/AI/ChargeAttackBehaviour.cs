using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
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
        private FacingBoxShape shape;
        private ChargeLaneIndicatorDriver indicators;
        private ChargeBurstMotion burst;
        private BoxOverlapDelivery delivery;

        protected override CombatMoveId MoveId => CombatMoveId.ChargeAttack;

        public override float PotentialDamage => Mathf.Max(0f, this.damage * this.DamageScale);

        protected override AttackIndicatorOrigin IndicatorGrowthOrigin =>
            AttackIndicatorGrowth.FromHorizontalFacing(this.FacingSign);

        internal float ActiveChargeDuration => this.activeChargeDuration;

        internal AttackExecutionPhase Phase => this.scheduler.Phase;

        internal float Remaining => this.scheduler.Remaining;

        internal IAttackIndicator LaneIndicator
        {
            get
            {
                this.EnsureInitialized();
                return this.indicators.Lane;
            }
        }

        internal IAttackIndicator BodyIndicator => this.ActiveAttackIndicator;

        protected override void Awake()
        {
            this.EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (this.shape != null)
            {
                return;
            }

            base.Awake();
            this.shape = new FacingBoxShape(
                () => this.ReadAttackSpace(),
                this.hitboxSize,
                this.hitboxOffset,
                () => this.FaceTarget(),
                scaleOffsetWithFacing: false);
            this.indicators = new ChargeLaneIndicatorDriver(
                () => this.telegraphVisual,
                () => this.MoveId,
                () => this.ReadAttackSpace(),
                () => this.activeChargeDistance,
                () => this.hitboxSize,
                () => this.hitboxOffset);
            this.burst = new ChargeBurstMotion(
                () => this.motionModule,
                () => this.attackFeedback,
                () => this.ReadAttackSpace(),
                () => this.chargeSpeed,
                () => this.activeChargeDuration);
            this.delivery = new BoxOverlapDelivery(
                () => this.damage * this.DamageScale,
                () => this.hitMask,
                this,
                () => this.transform.root,
                () => this.attackFeedback,
                CombatMoveId.ChargeAttack,
                showFeedbackOnEnter: false,
                refreshFeedbackEachTick: false);
            this.shape.ApplyTuning(this.hitboxSize, this.hitboxOffset);
            this.Timeline.SetParts(this.shape, this.indicators, this.burst, this.delivery);
        }

        public override bool Begin()
        {
            this.EnsureInitialized();
            if (!this.CanRun)
            {
                return false;
            }

            this.FaceTarget();
            this.shape.ApplyTuning(this.hitboxSize, this.hitboxOffset);
            var distanceScale = this.usePhaseDistanceScale && this.phaseProfile != null
                ? this.phaseProfile.ChargeDistanceScale
                : 1f;
            this.activeChargeDistance = Mathf.Max(1f, this.chargeDistance * distanceScale);
            this.activeChargeDuration = ChargeBurstMotion.ResolveActiveDuration(
                this.chargeDistance,
                this.chargeSpeed,
                distanceScale);
            this.BeginScheduledAttack(
                this.telegraphDuration * this.TempoScale,
                this.activeChargeDuration,
                this.recoveryDuration * this.TempoScale);
            return true;
        }
    }

    /// <summary>
    /// Charge telegraph volumes. The fill is the body that becomes dangerous when the tell ends.
    /// The lane is the path, not that impact.
    /// </summary>
    internal static class ChargeTelegraphLayout
    {
        public static void FillingVolume(
            Vector3 bodyPosition,
            Vector3 hitboxSize,
            Vector3 hitboxOffset,
            out Vector3 center,
            out Vector3 size)
        {
            center = bodyPosition + hitboxOffset;
            size = hitboxSize;
        }

        public static void LanePreview(
            Vector3 bodyPosition,
            int facingSign,
            float chargeDistance,
            Vector3 hitboxSize,
            Vector3 hitboxOffset,
            out Vector3 center,
            out Vector3 size)
        {
            var sign = facingSign >= 0 ? 1f : -1f;
            var distance = Mathf.Max(0f, chargeDistance);
            center = bodyPosition + (Vector3.right * sign * (distance * 0.5f)) + hitboxOffset;
            size = new Vector3(distance, hitboxSize.y, hitboxSize.z);
        }
    }
}
