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
        private ChargeAttackIndicator lanePreview;

        protected override CombatMoveId MoveId => CombatMoveId.ChargeAttack;

        public override float PotentialDamage => Mathf.Max(0f, this.damage * this.DamageScale);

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
            this.HideLanePreview();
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

        protected override void OnCancelled()
        {
            this.HideLanePreview();
        }

        private void ShowChargeTelegraph(bool isInitial)
        {
            var bodyPosition = this.transform.position;
            ChargeTelegraphLayout.FillingVolume(
                bodyPosition,
                this.hitboxSize,
                this.hitboxOffset,
                out var fillCenter,
                out var fillSize);
            ChargeTelegraphLayout.LanePreview(
                bodyPosition,
                this.FacingSign,
                this.activeChargeDistance,
                this.hitboxSize,
                this.hitboxOffset,
                out var laneCenter,
                out var laneSize);

            if (isInitial)
            {
                this.ShowTelegraph(fillCenter, fillSize);
                this.ShowLanePreview(laneCenter, laneSize);
            }
            else
            {
                this.UpdateTelegraphLayout(fillCenter, fillSize);
                this.lanePreview?.ShowOuterPreview(laneCenter, laneSize);
            }
        }

        private void ShowLanePreview(Vector3 center, Vector3 size)
        {
            this.HideLanePreview();
            if (this.telegraphVisual == null)
            {
                return;
            }

            this.lanePreview = this.telegraphVisual.AcquireCharge(trackActive: false);
            this.lanePreview.ShowOuterPreview(center, size);
        }

        private void HideLanePreview()
        {
            this.lanePreview?.Hide();
            this.lanePreview = null;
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
