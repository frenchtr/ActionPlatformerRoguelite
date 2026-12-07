using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using UnityEngine;
using AttackTelegraphVisual = TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackTelegraphVisual;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Attacks
{
    /// <summary>
    /// One slam indicator per zone, acquired with <c>AcquireSlam</c> rather than <c>Acquire(MoveId)</c>.
    /// Only zone 0 follows the player.
    /// </summary>
    public sealed class BarrageIndicatorDriver : IAttackIndicatorDriver
    {
        private readonly Func<AttackTelegraphVisual> visual;
        private readonly List<SlamAttackIndicator> zones = new();

        public BarrageIndicatorDriver(Func<AttackTelegraphVisual> visual)
        {
            this.visual = visual;
        }

        public IAttackIndicator Active { get; set; }

        public void Show(
            IAttackHitShape shape,
            float telegraphDuration,
            AttackIndicatorOrigin origin,
            float defenseWindowDuration = 0f)
        {
            this.zones.Clear();
            this.Active = null;
            var pool = this.visual();
            if (pool == null || shape == null || shape.IndicatorZoneCount == 0)
            {
                return;
            }

            var count = shape.IndicatorZoneCount;
            for (var i = 0; i < count; i++)
            {
                shape.CopyIndicatorZone(i, out var center, out var size);
                var slam = pool.AcquireSlam();
                slam.Show(center, size, telegraphDuration, origin, defenseWindowDuration);
                this.zones.Add(slam);
            }

            this.Active = this.zones[0];
        }

        public void TickTelegraph(
            IAttackHitShape shape,
            bool canTrackPlayer,
            float telegraphDuration,
            AttackIndicatorOrigin origin,
            float defenseWindowDuration = 0f)
        {
            if (!canTrackPlayer || shape == null || !shape.LayoutChanged || shape.IndicatorZoneCount == 0)
            {
                return;
            }

            shape.CopyIndicatorZone(0, out var center, out _);
            if (this.zones.Count > 0)
            {
                this.zones[0].MoveTo(center);
                return;
            }

            this.Active?.MoveTo(center);
        }

        public void OnActiveEnter()
        {
        }

        public void Release()
        {
            this.zones.Clear();
            this.Active = null;
        }
    }
}
