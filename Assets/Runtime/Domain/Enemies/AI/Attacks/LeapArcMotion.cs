using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators;
using UnityEngine;
using AIMotionModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AIMotionModule;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks
{
    /// <summary>
    /// Parabolic arc nested inside the telegraph. The landing hit is a separate Active beat.
    /// </summary>
    public sealed class LeapArcMotion : IAttackMotion
    {
        private readonly Func<AIMotionModule> motion;
        private readonly Func<float> jumpHeight;

        public LeapArcMotion(Func<AIMotionModule> motion, Func<float> jumpHeight)
        {
            this.motion = motion;
            this.jumpHeight = jumpHeight;
        }

        public bool ArcLaunched { get; private set; }

        public float LaunchedArcDuration { get; private set; }

        public float ScheduledArcDuration { get; set; }

        public void PrepareSwing()
        {
            this.ArcLaunched = false;
            this.LaunchedArcDuration = 0f;
        }

        public void OnTelegraphTick(
            float deltaTime,
            bool canTrackPlayer,
            IAttackHitShape shape,
            float telegraphRemaining,
            IAttackIndicator indicator)
        {
            if (!LeapSlamTiming.ShouldLaunch(this.ArcLaunched, telegraphRemaining, this.ScheduledArcDuration))
            {
                return;
            }

            this.ArcLaunched = true;
            this.LaunchedArcDuration = Mathf.Max(0.05f, telegraphRemaining);
            var center = Vector3.zero;
            if (shape != null && shape.DamageZoneCount > 0)
            {
                shape.CopyDamageZone(0, out center, out _);
            }

            this.motion()?.StartLeapArc(center.x, this.jumpHeight(), this.LaunchedArcDuration);
            this.Pin(indicator, center);
        }

        public void Pin(IAttackIndicator indicator, Vector3 center)
        {
            if (!this.ArcLaunched || indicator == null || !indicator.IsShowing)
            {
                return;
            }

            indicator.MoveTo(center);
        }

        public void OnActiveEnter(IAttackHitShape shape, float activeDuration)
        {
            this.motion()?.CancelMotion();
        }

        public void OnActiveTick(float deltaTime, IAttackHitShape shape)
        {
        }

        public void OnRecoveryEnter()
        {
        }

        public void OnCancel()
        {
            this.ArcLaunched = false;
            this.LaunchedArcDuration = 0f;
            this.ScheduledArcDuration = 0f;
        }
    }
}
