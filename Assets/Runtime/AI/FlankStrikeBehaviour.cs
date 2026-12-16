using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Attacks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Horde flank strike (APR-102): commit to the player's back when the arena
    /// allows it, approach during telegraph, then slash. BackstabDamage scores the hit.
    /// </summary>
    public sealed class FlankStrikeBehaviour : AICombatBehaviourBase
    {
        [Header("Flank Strike Tuning")]
        [SerializeField]
        private float telegraphDuration = 0.6f;

        [SerializeField]
        private float activeDuration = 0.25f;

        [SerializeField]
        private float recoveryDuration = 0.35f;

        [SerializeField]
        private float damage = 12f;

        [SerializeField]
        private Vector3 hitboxSize = new(1.1f, 1.1f, 1f);

        [SerializeField]
        private Vector3 hitboxOffset = new(0.75f, 0.7f, 0f);

        [SerializeField]
        private float strikeDepth = 1.2f;

        [SerializeField]
        private float approachStopDistance = 0.2f;

        private FacingBoxShape shape;
        private SingleIndicatorDriver indicators;
        private FlankApproachMotion approach;
        private BoxOverlapDelivery delivery;
        private float committedX;
        private bool committedBehind;

        protected override CombatMoveId MoveId => CombatMoveId.FlankStrike;

        public override float PotentialDamage => Mathf.Max(0f, this.damage * this.DamageScale);

        protected override AttackIndicatorOrigin IndicatorGrowthOrigin =>
            AttackIndicatorGrowth.FromHorizontalFacing(this.FacingSign);

        internal AttackExecutionPhase Phase => this.scheduler.Phase;

        internal float ScheduledTelegraphDuration => this.scheduler.TelegraphDuration;

        internal float CommittedX => this.committedX;

        internal bool CommittedBehind => this.committedBehind;

        protected override void Reset()
        {
            base.Reset();
            this.isParryable = true;
        }

        protected override void Awake()
        {
            base.Awake();
            this.EnsureParts();
        }

        public override bool Begin()
        {
            if (!this.CanRun)
            {
                return false;
            }

            this.EnsureParts();
            this.FaceTarget();
            this.CommitPlacement();
            this.shape.ApplyTuning(this.hitboxSize, this.hitboxOffset);
            this.BeginScheduledAttack(
                this.telegraphDuration * this.TempoScale,
                this.activeDuration,
                this.recoveryDuration * this.TempoScale);
            return true;
        }

        private void EnsureParts()
        {
            if (this.shape != null)
            {
                return;
            }

            this.shape = new FacingBoxShape(
                () => this.ReadAttackSpace(),
                this.hitboxSize,
                this.hitboxOffset,
                () => this.FaceTarget());
            this.indicators = new SingleIndicatorDriver(
                () => this.telegraphVisual,
                () => this.MoveId,
                IndicatorTracking.LayoutRefresh);
            this.approach = new FlankApproachMotion(
                () => this.commandBridge,
                () => this.ReadAttackSpace(),
                () => this.committedX,
                () => this.approachStopDistance);
            this.delivery = new BoxOverlapDelivery(
                () => this.damage * this.DamageScale,
                () => this.hitMask,
                this,
                () => this.transform.root,
                () => this.attackFeedback,
                CombatMoveId.FlankStrike,
                showFeedbackOnEnter: true,
                refreshFeedbackEachTick: true);
            this.shape.ApplyTuning(this.hitboxSize, this.hitboxOffset);
            this.Timeline.SetParts(this.shape, this.indicators, this.approach, this.delivery);
        }

        internal void CommitPlacement()
        {
            var space = this.ReadAttackSpace();
            var facing = space.HasTargetFacing
                ? space.TargetFacingSign
                : 1;
            this.committedX = FlankStrikePlacement.ResolveCommitX(
                space.HasTarget ? space.TargetPosition.x : space.BodyPosition.x,
                facing,
                this.strikeDepth,
                space.HasArena,
                space.ArenaMinX,
                space.ArenaMaxX,
                out this.committedBehind);
        }

        internal static float ExpectedBackstabAmount(float amount, float attackerX, float victimX, int victimFacingSign)
        {
            return BackstabDamage.Resolve(amount, attackerX, victimX, victimFacingSign);
        }
    }
}
