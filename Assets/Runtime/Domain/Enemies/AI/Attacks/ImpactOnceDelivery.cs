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
    /// One overlap at the locked center when Active begins. Later Active ticks do not hit again.
    /// </summary>
    public sealed class ImpactOnceDelivery : IAttackDelivery
    {
        private readonly Func<float> scaledDamage;
        private readonly Func<LayerMask> hitMask;
        private readonly IDamageSource source;
        private readonly Func<Transform> selfRoot;
        private readonly Func<AttackActiveFeedback> feedback;
        private readonly CombatMoveId moveId;

        public ImpactOnceDelivery(
            Func<float> scaledDamage,
            Func<LayerMask> hitMask,
            IDamageSource source,
            Func<Transform> selfRoot,
            Func<AttackActiveFeedback> feedback,
            CombatMoveId moveId)
        {
            this.scaledDamage = scaledDamage;
            this.hitMask = hitMask;
            this.source = source;
            this.selfRoot = selfRoot;
            this.feedback = feedback;
            this.moveId = moveId;
        }

        public int DetonationCount { get; private set; }

        public void OnActiveEnter(IAttackHitShape shape, HashSet<int> hitTargetsThisSwing)
        {
            if (shape != null && shape.DamageZoneCount > 0)
            {
                shape.CopyDamageZone(0, out var center, out var size);
                HitboxUtility.ApplyBoxDamage(
                    this.source,
                    this.selfRoot(),
                    center,
                    size,
                    this.scaledDamage(),
                    this.hitMask(),
                    hitTargetsThisSwing);
                this.feedback()?.ShowActive(center, size, this.moveId);
            }

            this.DetonationCount++;
        }

        public void OnActiveTick(float deltaTime, IAttackHitShape shape, HashSet<int> hitTargetsThisSwing)
        {
        }
    }
}
