using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using AIMotionModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AIMotionModule;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks
{
    /// <summary>
    /// Optional horizontal burst on Active enter. Distance is the gap to the target, capped by the tuning distance.
    /// </summary>
    public sealed class LungeMotion : IAttackMotion
    {
        private readonly Func<AIMotionModule> motion;
        private readonly AttackChain chain;
        private readonly Func<AttackSpace> readSpace;
        private readonly Func<float> lungeDistance;
        private readonly Func<bool> lungeOnFirstSwipe;
        private readonly Func<float> activeDuration;

        public LungeMotion(
            Func<AIMotionModule> motion,
            AttackChain chain,
            Func<AttackSpace> readSpace,
            Func<float> lungeDistance,
            Func<bool> lungeOnFirstSwipe,
            Func<float> activeDuration)
        {
            this.motion = motion;
            this.chain = chain;
            this.readSpace = readSpace;
            this.lungeDistance = lungeDistance;
            this.lungeOnFirstSwipe = lungeOnFirstSwipe;
            this.activeDuration = activeDuration;
        }

        public static float ResolveDistance(float bodyX, bool hasTarget, float targetX, float maxDistance)
        {
            var gap = hasTarget ? Mathf.Abs(targetX - bodyX) - 1.2f : 0f;
            return Mathf.Clamp(gap, 0f, maxDistance);
        }

        public void OnTelegraphTick(
            float deltaTime,
            bool canTrackPlayer,
            IAttackHitShape shape,
            float telegraphRemaining,
            IAttackIndicator indicator)
        {
        }

        public void OnActiveEnter(IAttackHitShape shape, float scheduledActiveDuration)
        {
            var distance = this.lungeDistance();
            var shouldLunge = distance > 0f && (this.chain.Index > 0 || this.lungeOnFirstSwipe());
            var module = this.motion();
            if (!shouldLunge || module == null)
            {
                return;
            }

            var space = this.readSpace();
            var travel = ResolveDistance(space.BodyPosition.x, space.HasTarget, space.TargetPosition.x, distance);
            if (travel <= 0.05f)
            {
                return;
            }

            var duration = this.activeDuration();
            var speed = travel / Mathf.Max(0.01f, duration > 0f ? duration : scheduledActiveDuration);
            module.StartHorizontalBurst(space.FacingSign, speed, duration, stopOnWall: true);
        }

        public void OnActiveTick(float deltaTime, IAttackHitShape shape)
        {
        }

        public void OnRecoveryEnter()
        {
            this.motion()?.CancelMotion();
        }

        public void OnCancel()
        {
            this.motion()?.CancelMotion();
        }
    }
}
