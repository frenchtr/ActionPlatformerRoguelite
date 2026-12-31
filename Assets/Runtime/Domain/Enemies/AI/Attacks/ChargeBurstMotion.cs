using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using AIMotionModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AIMotionModule;
using AttackActiveFeedback = TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackActiveFeedback;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks
{
    /// <summary>
    /// KCC horizontal burst for the charge. Wall contact hides feedback. The burst itself is cancelled on Recovery.
    /// </summary>
    public sealed class ChargeBurstMotion : IAttackMotion
    {
        private readonly Func<AIMotionModule> motion;
        private readonly Func<AttackActiveFeedback> feedback;
        private readonly Func<AttackSpace> readSpace;
        private readonly Func<float> speed;
        private readonly Func<float> activeDuration;

        public ChargeBurstMotion(
            Func<AIMotionModule> motion,
            Func<AttackActiveFeedback> feedback,
            Func<AttackSpace> readSpace,
            Func<float> speed,
            Func<float> activeDuration)
        {
            this.motion = motion;
            this.feedback = feedback;
            this.readSpace = readSpace;
            this.speed = speed;
            this.activeDuration = activeDuration;
        }

        public static float ResolveActiveDuration(float distance, float chargeSpeed, float distanceScale)
        {
            var scaled = Mathf.Max(1f, distance * distanceScale);
            return scaled / Mathf.Max(1f, chargeSpeed);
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
            var duration = this.activeDuration();
            if (duration <= 0f)
            {
                duration = scheduledActiveDuration;
            }

            var module = this.motion();
            if (module != null)
            {
                var space = this.readSpace();
                module.StartHorizontalBurst(space.FacingSign, this.speed(), duration, stopOnWall: true);
            }

            this.ShowBody(shape);
        }

        public void OnActiveTick(float deltaTime, IAttackHitShape shape)
        {
            var module = this.motion();
            if (module != null && module.HitWallDuringBurst)
            {
                this.feedback()?.HideActive();
                return;
            }

            if (shape == null || shape.DamageZoneCount == 0)
            {
                return;
            }

            shape.CopyDamageZone(0, out var center, out var size);
            this.feedback()?.ShowActive(center, size, CombatMoveId.ChargeAttack);
            this.feedback()?.TickChargeTrail(center, size);
        }

        public void OnRecoveryEnter()
        {
            this.motion()?.CancelMotion();
        }

        public void OnCancel()
        {
            this.motion()?.CancelMotion();
        }

        private void ShowBody(IAttackHitShape shape)
        {
            if (shape == null || shape.DamageZoneCount == 0)
            {
                return;
            }

            shape.CopyDamageZone(0, out var center, out var size);
            this.feedback()?.ShowActive(center, size, CombatMoveId.ChargeAttack);
        }
    }
}
