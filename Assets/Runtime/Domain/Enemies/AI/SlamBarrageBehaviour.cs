using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Places one slam zone on the player and spreads remaining zones across arena slots
    /// via <see cref="BarrageLayout"/>, telegraphing and detonating all zones simultaneously.
    /// </summary>
    public sealed class SlamBarrageBehaviour : AICombatBehaviourBase
    {
        [Header("Slam Barrage Tuning")]
        [SerializeField]
        private float telegraphDuration = 1.3f;

        [SerializeField]
        private float activeDuration = 0.35f;

        [SerializeField]
        private float recoveryDuration = 0.9f;

        [SerializeField]
        private float damage = 18f;

        [SerializeField]
        private Vector3 zoneSize = new(2.6f, 1.2f, 1.5f);

        [SerializeField]
        private float slamHeight = 0.6f;

        [Min(2)]
        [SerializeField]
        private int defaultZoneCount = 4;

        [SerializeField]
        private bool usePhaseZoneCount = true;

        private BarrageShape shape;
        private BarrageIndicatorDriver indicators;
        private BoxOverlapDelivery delivery;

        protected override CombatMoveId MoveId => CombatMoveId.SlamBarrage;

        public override float PotentialDamage => Mathf.Max(0f, this.damage * this.DamageScale);

        internal int ZoneCount => this.shape.ZoneCount;

        internal float ZoneX(int index) => this.shape.ZoneX(index);

        internal AttackExecutionPhase Phase => this.scheduler.Phase;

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
            this.shape = new BarrageShape(
                () => this.ReadAttackSpace(),
                this.zoneSize,
                this.slamHeight,
                () => Random.value);
            this.indicators = new BarrageIndicatorDriver(() => this.telegraphVisual);
            this.delivery = new BoxOverlapDelivery(
                () => this.damage * this.DamageScale,
                () => this.hitMask,
                this,
                () => this.transform.root,
                () => this.attackFeedback,
                CombatMoveId.SlamBarrage,
                showFeedbackOnEnter: true,
                refreshFeedbackEachTick: false);
            this.CopyTuning();
            this.Timeline.SetParts(this.shape, this.indicators, null, this.delivery);
        }

        public override bool Begin()
        {
            this.EnsureInitialized();
            if (!this.CanRun)
            {
                return false;
            }

            this.FaceTarget();
            this.CopyTuning();
            this.BeginScheduledAttack(
                this.telegraphDuration * this.TempoScale,
                this.activeDuration,
                this.recoveryDuration * this.TempoScale);
            return true;
        }

        private void CopyTuning()
        {
            var count = PhaseCounts.Resolve(
                PhaseCountSource.BarrageZones,
                this.usePhaseZoneCount,
                this.phaseProfile,
                this.defaultZoneCount);
            this.shape.ApplyTuning(this.zoneSize, this.slamHeight, count);
        }
    }
}
