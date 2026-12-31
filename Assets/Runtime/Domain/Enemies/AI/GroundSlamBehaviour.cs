using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Telegraphs a ground shockwave zone at the player's X position, locks before detonation,
    /// and deals AoE damage on the active phase.
    /// </summary>
    public sealed class GroundSlamBehaviour : AICombatBehaviourBase
    {
        [Header("Ground Slam Tuning")]
        [SerializeField]
        private float telegraphDuration = 0.9f;

        [SerializeField]
        private float activeDuration = 0.25f;

        [SerializeField]
        private float recoveryDuration = 0.6f;

        [SerializeField]
        private float damage = 20f;

        [SerializeField]
        private Vector3 hitboxSize = new(3.5f, 1.2f, 1.5f);

        [SerializeField]
        private float slamHeight = 0.6f;

        private AnchoredBoxShape shape;
        private SingleIndicatorDriver indicators;
        private BoxOverlapDelivery delivery;

        protected override CombatMoveId MoveId => CombatMoveId.GroundSlam;

        public override float PotentialDamage => Mathf.Max(0f, this.damage * this.DamageScale);

        internal Vector3 LockedCenter => this.shape.Center;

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
            this.shape = new AnchoredBoxShape(() => this.ReadAttackSpace(), this.hitboxSize, this.slamHeight);
            this.indicators = new SingleIndicatorDriver(
                () => this.telegraphVisual,
                () => this.MoveId,
                IndicatorTracking.MoveTo);
            this.delivery = new BoxOverlapDelivery(
                () => this.damage * this.DamageScale,
                () => this.hitMask,
                this,
                () => this.transform.root,
                () => this.attackFeedback,
                CombatMoveId.GroundSlam,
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
            this.shape.ApplyTuning(this.hitboxSize, this.slamHeight);
        }
    }
}
