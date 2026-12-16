using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using UnityEngine;
using AICommandBridge = TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AICommandBridge;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Attacks
{
    /// <summary>
    /// Walks toward a committed flank X during telegraph, then stops for the hit.
    /// </summary>
    public sealed class FlankApproachMotion : IAttackMotion
    {
        private readonly Func<AICommandBridge> bridge;
        private readonly Func<AttackSpace> readSpace;
        private readonly Func<float> commitX;
        private readonly Func<float> stopDistance;

        public FlankApproachMotion(
            Func<AICommandBridge> bridge,
            Func<AttackSpace> readSpace,
            Func<float> commitX,
            Func<float> stopDistance)
        {
            this.bridge = bridge;
            this.readSpace = readSpace;
            this.commitX = commitX;
            this.stopDistance = stopDistance;
        }

        public void OnTelegraphTick(
            float deltaTime,
            bool canTrackPlayer,
            IAttackHitShape shape,
            float telegraphRemaining,
            IAttackIndicator indicator)
        {
            var space = this.readSpace();
            var delta = this.commitX() - space.BodyPosition.x;
            var stop = Mathf.Max(0.05f, this.stopDistance());
            if (Mathf.Abs(delta) <= stop)
            {
                this.bridge()?.Stop();
                return;
            }

            this.bridge()?.SetMoveX(delta > 0f ? 1f : -1f);
        }

        public void OnActiveEnter(IAttackHitShape shape, float activeDuration)
        {
            this.bridge()?.Stop();
        }

        public void OnActiveTick(float deltaTime, IAttackHitShape shape)
        {
        }

        public void OnRecoveryEnter()
        {
            this.bridge()?.Stop();
        }

        public void OnCancel()
        {
            this.bridge()?.Stop();
        }
    }
}
