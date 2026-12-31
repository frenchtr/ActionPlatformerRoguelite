using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Telegraphs a destination marker behind the player (clamped to arena bounds) and blinks there
    /// via <see cref="AIMotionModule.RequestTeleport"/> so KCC updates cleanly without sweep artifacts.
    /// </summary>
    public sealed class WarpBehaviour : AICombatBehaviourBase
    {
        [Header("Warp Tuning")]
        [SerializeField]
        private float telegraphDuration = 0.6f;

        [SerializeField]
        private float activeDuration = 0.1f;

        [SerializeField]
        private float recoveryDuration = 0.15f;

        [SerializeField]
        private float warpBehindOffset = 2.2f;

        [SerializeField]
        private Vector3 markerSize = new(1.4f, 2.2f, 1.2f);

        private WarpMarkerShape shape;
        private SingleIndicatorDriver indicators;
        private WarpMotion warp;

        protected override CombatMoveId MoveId => CombatMoveId.Warp;

        internal float DestinationX => this.shape.DestinationX;

        internal Vector3 BodyPosition => this.transform.position;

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
            this.shape = new WarpMarkerShape(() => this.ReadAttackSpace(), this.markerSize, this.warpBehindOffset);
            this.indicators = new SingleIndicatorDriver(
                () => this.telegraphVisual,
                () => this.MoveId,
                IndicatorTracking.MoveTo);
            this.warp = new WarpMotion(
                () => this.motionModule,
                () => this.commandBridge,
                () => this.attackFeedback,
                () => this.ReadAttackSpace(),
                () => this.transform,
                this.shape);
            this.shape.ApplyTuning(this.markerSize, this.warpBehindOffset);
            this.Timeline.SetParts(this.shape, this.indicators, this.warp, null);
        }

        public override bool Begin()
        {
            this.EnsureInitialized();
            if (!this.CanRun)
            {
                return false;
            }

            this.FaceTarget();
            this.shape.ApplyTuning(this.markerSize, this.warpBehindOffset);
            this.BeginScheduledAttack(
                this.telegraphDuration * this.TempoScale,
                this.activeDuration,
                this.recoveryDuration * this.TempoScale);
            return true;
        }
    }
}
