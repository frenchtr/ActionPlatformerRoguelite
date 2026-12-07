using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using UnityEngine;
using AttackTelegraphVisual = TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackTelegraphVisual;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Attacks
{
    public enum IndicatorTracking
    {
        MoveTo = 0,
        LayoutRefresh = 1,
    }

    /// <summary>
    /// One indicator. <see cref="IndicatorTracking.MoveTo"/> slides it.
    /// <see cref="IndicatorTracking.LayoutRefresh"/> calls Show again so a facing flip can retarget growth.
    /// </summary>
    public sealed class SingleIndicatorDriver : IAttackIndicatorDriver
    {
        private readonly Func<AttackTelegraphVisual> visual;
        private readonly Func<CombatMoveId> moveId;
        private readonly IndicatorTracking tracking;

        public SingleIndicatorDriver(
            Func<AttackTelegraphVisual> visual,
            Func<CombatMoveId> moveId,
            IndicatorTracking tracking)
        {
            this.visual = visual;
            this.moveId = moveId;
            this.tracking = tracking;
        }

        public IAttackIndicator Active { get; set; }

        public void Show(
            IAttackHitShape shape,
            float telegraphDuration,
            AttackIndicatorOrigin origin,
            float defenseWindowDuration = 0f)
        {
            var pool = this.visual();
            if (pool == null || shape == null || shape.IndicatorZoneCount == 0)
            {
                this.Active = null;
                return;
            }

            shape.CopyIndicatorZone(0, out var center, out var size);
            if (this.Active == null || !this.Active.IsShowing)
            {
                this.Active = pool.Acquire(this.moveId());
            }

            this.Active.Show(center, size, telegraphDuration, origin, defenseWindowDuration);
        }

        public void TickTelegraph(
            IAttackHitShape shape,
            bool canTrackPlayer,
            float telegraphDuration,
            AttackIndicatorOrigin origin,
            float defenseWindowDuration = 0f)
        {
            if (!canTrackPlayer || shape == null || !shape.LayoutChanged)
            {
                return;
            }

            shape.CopyIndicatorZone(0, out var center, out var size);
            if (this.tracking == IndicatorTracking.MoveTo)
            {
                this.Active?.MoveTo(center);
                return;
            }

            if (this.Active != null && this.Active.IsShowing)
            {
                this.Active.Show(center, size, telegraphDuration, origin, defenseWindowDuration);
                return;
            }

            this.Show(shape, telegraphDuration, origin, defenseWindowDuration);
        }

        public void OnActiveEnter()
        {
        }

        public void Release()
        {
            this.Active = null;
        }
    }
}
