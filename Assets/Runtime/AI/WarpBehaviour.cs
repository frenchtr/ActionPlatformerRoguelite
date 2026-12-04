using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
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

        private float destinationX;

        protected override CombatMoveId MoveId => CombatMoveId.Warp;

        public override bool Begin()
        {
            if (!this.CanRun)
            {
                return false;
            }

            this.FaceTarget();
            this.destinationX = this.ComputeDestinationX();

            this.BeginScheduledAttack(
                this.telegraphDuration * this.TempoScale,
                this.activeDuration,
                this.recoveryDuration * this.TempoScale);

            this.telegraphVisual?.Show(this.MarkerCenter(), this.markerSize, CombatMoveId.Warp);
            return true;
        }

        protected override void OnTelegraphTick(float deltaTime, bool canTrackPlayer)
        {
            if (!canTrackPlayer)
            {
                return;
            }

            this.destinationX = this.ComputeDestinationX();
            this.telegraphVisual?.MoveTo(this.MarkerCenter());
        }

        protected override void OnActiveEnter()
        {
            var dest = new Vector3(this.destinationX, this.transform.position.y, this.transform.position.z);
            if (this.motionModule != null)
            {
                this.motionModule.RequestTeleport(dest);
            }
            else
            {
                this.transform.position = dest;
            }

            var target = this.PlayerTarget;
            if (target != null)
            {
                var facingAfterWarp = target.position.x >= dest.x ? 1 : -1;
                this.commandBridge?.FaceDirection(facingAfterWarp);
            }

            var ghostCenter = dest + (Vector3.up * (this.markerSize.y * 0.5f));
            this.attackFeedback?.ShowActive(ghostCenter, this.markerSize, CombatMoveId.Warp);
            this.attackFeedback?.TickChargeTrail(ghostCenter, this.markerSize);
        }

        private float ComputeDestinationX()
        {
            var target = this.PlayerTarget;
            var currentX = this.transform.position.x;
            if (target == null)
            {
                return currentX;
            }

            var direction = target.position.x >= currentX ? 1f : -1f;
            var raw = target.position.x + (direction * this.warpBehindOffset);
            if (this.arenaBoundsSensor != null)
            {
                return Mathf.Clamp(raw, this.arenaBoundsSensor.ArenaMinX, this.arenaBoundsSensor.ArenaMaxX);
            }

            return raw;
        }

        private Vector3 MarkerCenter()
        {
            return new Vector3(
                this.destinationX,
                this.transform.position.y + (this.markerSize.y * 0.5f),
                this.transform.position.z);
        }
    }
}
