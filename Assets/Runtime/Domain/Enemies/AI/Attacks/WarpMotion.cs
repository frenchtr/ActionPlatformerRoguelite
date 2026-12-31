using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using AICommandBridge = TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AICommandBridge;
using AIMotionModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AIMotionModule;
using AttackActiveFeedback = TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackActiveFeedback;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks
{
    /// <summary>
    /// Teleports to the marker on Active enter, then faces the player. No damage.
    /// </summary>
    public sealed class WarpMotion : IAttackMotion
    {
        private readonly Func<AIMotionModule> motion;
        private readonly Func<AICommandBridge> bridge;
        private readonly Func<AttackActiveFeedback> feedback;
        private readonly Func<AttackSpace> readSpace;
        private readonly Func<Transform> body;
        private readonly WarpMarkerShape marker;

        public WarpMotion(
            Func<AIMotionModule> motion,
            Func<AICommandBridge> bridge,
            Func<AttackActiveFeedback> feedback,
            Func<AttackSpace> readSpace,
            Func<Transform> body,
            WarpMarkerShape marker)
        {
            this.motion = motion;
            this.bridge = bridge;
            this.feedback = feedback;
            this.readSpace = readSpace;
            this.body = body;
            this.marker = marker;
        }

        public void OnTelegraphTick(
            float deltaTime,
            bool canTrackPlayer,
            IAttackHitShape shape,
            float telegraphRemaining,
            IAttackIndicator indicator)
        {
        }

        public void OnActiveEnter(IAttackHitShape shape, float activeDuration)
        {
            var space = this.readSpace();
            this.marker.CopyIndicatorZone(0, out var ghostCenter, out var markerSize);
            var destination = new Vector3(this.marker.DestinationX, space.BodyPosition.y, space.BodyPosition.z);
            var module = this.motion();
            if (module != null)
            {
                module.RequestTeleport(destination);
            }
            else
            {
                var transform = this.body();
                if (transform != null)
                {
                    transform.position = destination;
                }
            }

            if (space.HasTarget)
            {
                var facing = space.TargetPosition.x >= destination.x ? 1 : -1;
                this.bridge()?.FaceDirection(facing);
            }

            this.feedback()?.ShowActive(ghostCenter, markerSize, CombatMoveId.Warp);
            this.feedback()?.TickChargeTrail(ghostCenter, markerSize);
        }

        public void OnActiveTick(float deltaTime, IAttackHitShape shape)
        {
        }

        public void OnRecoveryEnter()
        {
        }

        public void OnCancel()
        {
        }
    }
}
