using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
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

        private ArenaBeamShape shape;
        private SingleIndicatorDriver indicators;
        private BoxOverlapDelivery delivery;
        private AttackChain chain;

        protected override CombatMoveId MoveId => CombatMoveId.BeamAttack;

        public override float PotentialDamage => Mathf.Max(0f, this.damage * this.DamageScale);

        protected override AttackIndicatorOrigin IndicatorGrowthOrigin =>
            AttackIndicatorGrowth.FromHorizontalFacing(this.FacingSign);

        internal AttackExecutionPhase Phase => this.scheduler.Phase;

        internal float ScheduledTelegraphDuration => this.scheduler.TelegraphDuration;

        internal float Remaining => this.scheduler.Remaining;

        internal Vector3 BeamCenter
        {
            get
            {
                this.shape.CopyDamageZone(0, out var center, out _);
                return center;
            }
        }

        internal Vector3 BeamSize
        {
            get
            {
                this.shape.CopyDamageZone(0, out _, out var size);
                return size;
            }
        }

        protected override void Awake()
        {
            this.EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (this.chain != null)
            {
                return;
            }

            base.Awake();
            this.chain = new AttackChain();
            this.shape = new ArenaBeamShape(
                () => this.ReadAttackSpace(),
                this.beamHeight,
                this.beamThickness,
                this.beamDepth,
                () => this.FaceTarget());
            this.indicators = new SingleIndicatorDriver(
                () => this.telegraphVisual,
                () => this.MoveId,
                IndicatorTracking.LayoutRefresh);
            this.delivery = new BoxOverlapDelivery(
                () => this.damage * this.DamageScale,
                () => this.hitMask,
                this,
                () => this.transform.root,
                () => this.attackFeedback,
                CombatMoveId.BeamAttack,
                showFeedbackOnEnter: true,
                refreshFeedbackEachTick: false);
            this.shape.ApplyTuning(this.beamHeight, this.beamThickness, this.beamDepth);
            this.Timeline.SetParts(this.shape, this.indicators, null, this.delivery);
            this.Timeline.Host.OnCompleted = this.OnChainCompleted;
            this.Timeline.Host.OnCancelled = this.chain.Reset;
        }

        public override bool Begin()
        {
            this.EnsureInitialized();
            if (!this.CanRun)
            {
                return false;
            }

            var count = PhaseCounts.Resolve(
                PhaseCountSource.BeamSweeps,
                this.usePhaseSweepCount,
                this.phaseProfile,
                1);
            this.chain.Start(count);
            this.StartCurrentSweep();
            return true;
        }

        private void StartCurrentSweep()
        {
            this.FaceTarget();
            this.shape.ApplyTuning(this.beamHeight, this.beamThickness, this.beamDepth);
            var scale = this.chain.IsFirst ? 1f : this.chainScale;
            this.BeginScheduledAttack(
                this.telegraphDuration * scale * this.TempoScale,
                this.activeDuration,
                this.recoveryDuration * scale * this.TempoScale);
        }

        private void OnChainCompleted()
        {
            if (this.chain.TryAdvance())
            {
                this.StartCurrentSweep();
            }
        }
    }
}
