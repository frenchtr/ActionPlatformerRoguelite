using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.CombatVfx;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Telegraphed directional melee slash supporting single hits (Horde) and multi-swipe lunging combos (Elite/Boss).
    /// Melee slash is the v1 parryable telegraph (APR-135).
    /// </summary>
    public sealed class MeleeSlashBehaviour : AICombatBehaviourBase
    {
        [Header("Slash Tuning")]
        [SerializeField]
        private float telegraphDuration = 0.55f;

        [SerializeField]
        private float activeDuration = 0.2f;

        [SerializeField]
        private float recoveryDuration = 0.35f;

        [SerializeField]
        private float damage = 15f;

        [SerializeField]
        private Vector3 hitboxSize = new(2f, 1.6f, 1.2f);

        [SerializeField]
        private Vector3 hitboxOffset = new(1.2f, 1f, 0f);

        [Header("Combo & Lunge")]
        [SerializeField]
        private float lungeDistance;

        [SerializeField]
        private bool lungeOnFirstSwipe;

        [Min(1)]
        [SerializeField]
        private int baseSwipeCount = 1;

        [SerializeField]
        private bool usePhaseSwipeCount;

        [SerializeField]
        private float comboTelegraphScale = 0.45f;

        [SerializeField]
        private float comboRecoveryScale = 0.4f;

        private FacingBoxShape shape;
        private SingleIndicatorDriver indicators;
        private LungeMotion lunge;
        private BoxOverlapDelivery delivery;
        private AttackChain chain;

        protected override CombatMoveId MoveId => CombatMoveId.MeleeSlash;

        public override float PotentialDamage => Mathf.Max(0f, this.damage * this.DamageScale);

        protected override AttackIndicatorOrigin IndicatorGrowthOrigin =>
            AttackIndicatorGrowth.FromHorizontalFacing(this.FacingSign);

        internal AttackExecutionPhase Phase => this.scheduler.Phase;

        internal float ScheduledTelegraphDuration => this.scheduler.TelegraphDuration;

        internal int SwipeIndex => this.chain.Index;

        protected override void Reset()
        {
            base.Reset();
            this.isParryable = true;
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
            this.shape = new FacingBoxShape(
                () => this.ReadAttackSpace(),
                this.hitboxSize,
                this.hitboxOffset,
                () => this.FaceTarget());
            this.indicators = new SingleIndicatorDriver(
                () => this.telegraphVisual,
                () => this.MoveId,
                IndicatorTracking.LayoutRefresh);
            this.lunge = new LungeMotion(
                () => this.motionModule,
                this.chain,
                () => this.ReadAttackSpace(),
                () => this.lungeDistance,
                () => this.lungeOnFirstSwipe,
                () => this.activeDuration);
            this.delivery = new BoxOverlapDelivery(
                () => this.damage * this.DamageScale,
                () => this.hitMask,
                this,
                () => this.transform.root,
                () => this.attackFeedback,
                CombatMoveId.MeleeSlash,
                showFeedbackOnEnter: false,
                refreshFeedbackEachTick: false,
                onConnected: this.OnSlashConnected);
            this.shape.ApplyTuning(this.hitboxSize, this.hitboxOffset);
            this.Timeline.SetParts(this.shape, this.indicators, this.lunge, this.delivery);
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
                PhaseCountSource.ComboSwipes,
                this.usePhaseSwipeCount,
                this.phaseProfile,
                this.baseSwipeCount);
            this.chain.Start(count);
            this.StartCurrentSwipe();
            return true;
        }

        private void StartCurrentSwipe()
        {
            this.FaceTarget();
            this.shape.ApplyTuning(this.hitboxSize, this.hitboxOffset);
            var telegraphScale = this.chain.IsFirst ? 1f : this.comboTelegraphScale;
            var recoveryScale = this.chain.IsLast ? 1f : this.comboRecoveryScale;
            this.BeginScheduledAttack(
                this.telegraphDuration * telegraphScale * this.TempoScale,
                this.activeDuration,
                this.recoveryDuration * recoveryScale * this.TempoScale);
        }

        private void OnSlashConnected(Vector3 center)
        {
            var strike = this.telegraphVisual != null
                ? this.telegraphVisual.GetComponent<SlashStrikeVfx>()
                : null;
            strike?.Impact(center, this.StrikeFacingSign);
        }

        private void OnChainCompleted()
        {
            if (this.chain.TryAdvance())
            {
                this.StartCurrentSwipe();
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.7f, 0.15f, 0.35f);
            Gizmos.DrawWireCube(this.GetSlashCenter(), this.hitboxSize);
        }

        private Vector3 GetSlashCenter()
        {
            return this.transform.position
                + (Vector3.up * this.hitboxOffset.y)
                + (Vector3.right * this.FacingSign * this.hitboxOffset.x);
        }
    }
}
