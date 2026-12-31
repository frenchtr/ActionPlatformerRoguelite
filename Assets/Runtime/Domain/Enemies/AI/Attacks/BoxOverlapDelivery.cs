using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using AttackActiveFeedback = TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackActiveFeedback;
using HitboxUtility = TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.HitboxUtility;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks
{
    /// <summary>
    /// Overlaps every damage zone on each Active tick. Hit-once is the shared swing set.
    /// </summary>
    public sealed class BoxOverlapDelivery : IAttackDelivery
    {
        private readonly Func<float> scaledDamage;
        private readonly Func<LayerMask> hitMask;
        private readonly IDamageSource source;
        private readonly Func<Transform> selfRoot;
        private readonly Func<AttackActiveFeedback> feedback;
        private readonly CombatMoveId moveId;
        private readonly bool showFeedbackOnEnter;
        private readonly bool refreshFeedbackEachTick;
        private readonly Action<Vector3> onConnected;
        private bool connectedAnnounced;

        public BoxOverlapDelivery(
            Func<float> scaledDamage,
            Func<LayerMask> hitMask,
            IDamageSource source,
            Func<Transform> selfRoot,
            Func<AttackActiveFeedback> feedback,
            CombatMoveId moveId,
            bool showFeedbackOnEnter,
            bool refreshFeedbackEachTick,
            Action<Vector3> onConnected = null)
        {
            this.scaledDamage = scaledDamage;
            this.hitMask = hitMask;
            this.source = source;
            this.selfRoot = selfRoot;
            this.feedback = feedback;
            this.moveId = moveId;
            this.showFeedbackOnEnter = showFeedbackOnEnter;
            this.refreshFeedbackEachTick = refreshFeedbackEachTick;
            this.onConnected = onConnected;
        }

        public void OnActiveEnter(IAttackHitShape shape, HashSet<int> hitTargetsThisSwing)
        {
            this.connectedAnnounced = false;
            if (!this.showFeedbackOnEnter)
            {
                return;
            }

            this.ShowFeedback(shape);
        }

        public void OnActiveTick(float deltaTime, IAttackHitShape shape, HashSet<int> hitTargetsThisSwing)
        {
            if (shape == null)
            {
                return;
            }

            var damage = this.scaledDamage();
            var mask = this.hitMask();
            var root = this.selfRoot();
            var zones = shape.DamageZoneCount;
            for (var i = 0; i < zones; i++)
            {
                shape.CopyDamageZone(i, out var center, out var size);
                var applied = HitboxUtility.ApplyBoxDamage(this.source, root, center, size, damage, mask, hitTargetsThisSwing);
                if (applied > 0 && !this.connectedAnnounced)
                {
                    this.connectedAnnounced = true;
                    this.onConnected?.Invoke(center);
                }
            }

            if (this.refreshFeedbackEachTick)
            {
                this.ShowFeedback(shape);
            }
        }

        private void ShowFeedback(IAttackHitShape shape)
        {
            if (shape == null || shape.DamageZoneCount == 0)
            {
                return;
            }

            shape.CopyDamageZone(0, out var center, out var size);
            this.feedback()?.ShowActive(center, size, this.moveId);
        }
    }
}
