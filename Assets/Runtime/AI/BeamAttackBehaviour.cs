using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Fires a low arena-spanning horizontal beam from the entity to the facing wall.
    /// </summary>
    public sealed class BeamAttackBehaviour : AICombatBehaviourBase
    {
        [Header("Beam Tuning")]
        [SerializeField]
        private float telegraphDuration = 1.1f;

        [SerializeField]
        private float activeDuration = 0.35f;

        [SerializeField]
        private float recoveryDuration = 0.7f;

        [SerializeField]
        private float damage = 16f;

        [SerializeField]
        private float beamHeight = 0.9f;

        [SerializeField]
        private float beamThickness = 1f;

        [SerializeField]
        private float beamDepth = 1.2f;

        [SerializeField]
        private bool usePhaseSweepCount = true;

        [SerializeField]
        private float chainScale = 0.4f;

        private int currentSweepIndex;
        private int totalSweeps;

        protected override CombatMoveId MoveId => CombatMoveId.BeamAttack;

        public override float PotentialDamage => Mathf.Max(0f, this.damage * this.DamageScale);

        protected override AttackIndicatorOrigin IndicatorGrowthOrigin =>
            AttackIndicatorGrowth.FromHorizontalFacing(this.FacingSign);

        public override bool Begin()
        {
            if (!this.CanRun)
            {
                return false;
            }

            this.totalSweeps = this.usePhaseSweepCount && this.phaseProfile != null
                ? this.phaseProfile.BeamSweeps
                : 1;
            this.currentSweepIndex = 0;

            this.StartCurrentSweep();
            return true;
        }

        private void StartCurrentSweep()
        {
            this.FaceTarget();

            var scale = this.currentSweepIndex == 0 ? 1f : this.chainScale;
            this.BeginScheduledAttack(
                this.telegraphDuration * scale * this.TempoScale,
                this.activeDuration,
                this.recoveryDuration * scale * this.TempoScale);

            this.ShowBeamTelegraph(isInitial: true);
        }

        protected override void OnTelegraphTick(float deltaTime, bool canTrackPlayer)
        {
            if (canTrackPlayer && this.FaceTarget())
            {
                this.ShowBeamTelegraph(isInitial: false);
            }
        }

        protected override void OnActiveEnter()
        {
            this.attackFeedback?.ShowActive(this.ComputeBeamCenter(), this.ComputeBeamSize(), CombatMoveId.BeamAttack);
        }

        protected override void OnActiveTick(float deltaTime)
        {
            this.ApplyDamageBox(this.ComputeBeamCenter(), this.ComputeBeamSize(), this.damage * this.DamageScale);
        }

        protected override void OnCompleted()
        {
            this.currentSweepIndex++;
            if (this.currentSweepIndex < this.totalSweeps)
            {
                this.StartCurrentSweep();
            }
        }

        protected override void OnCancelled()
        {
            this.currentSweepIndex = 0;
            this.totalSweeps = 0;
        }

        private void ShowBeamTelegraph(bool isInitial)
        {
            var center = this.ComputeBeamCenter();
            var size = this.ComputeBeamSize();
            if (isInitial)
            {
                this.ShowTelegraph(center, size);
            }
            else
            {
                this.UpdateTelegraphLayout(center, size);
            }
        }

        private Vector3 ComputeBeamSize()
        {
            var length = 14f;
            if (this.arenaBoundsSensor != null)
            {
                var wallX = this.FacingSign > 0 ? this.arenaBoundsSensor.ArenaMaxX : this.arenaBoundsSensor.ArenaMinX;
                length = Mathf.Abs(wallX - this.transform.position.x) + this.arenaBoundsSensor.ArenaEdgeMargin;
            }

            return new Vector3(Mathf.Max(4f, length), this.beamThickness, this.beamDepth);
        }

        private Vector3 ComputeBeamCenter()
        {
            var size = this.ComputeBeamSize();
            return this.transform.position
                + (Vector3.right * this.FacingSign * (size.x * 0.5f))
                + (Vector3.up * this.beamHeight);
        }
    }
}
