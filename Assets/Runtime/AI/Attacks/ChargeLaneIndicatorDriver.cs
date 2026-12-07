using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Attacks
{
    /// <summary>
    /// Body fill plus an untracked lane preview. The lane is acquired with <c>trackActive: false</c>.
    /// </summary>
    public sealed class ChargeLaneIndicatorDriver : IAttackIndicatorDriver
    {
        private readonly Func<AttackTelegraphVisual> visual;
        private readonly Func<CombatMoveId> moveId;
        private readonly Func<AttackSpace> readSpace;
        private readonly Func<float> chargeDistance;
        private readonly Func<Vector3> hitboxSize;
        private readonly Func<Vector3> hitboxOffset;
        private ChargeAttackIndicator lane;

        public ChargeLaneIndicatorDriver(
            Func<AttackTelegraphVisual> visual,
            Func<CombatMoveId> moveId,
            Func<AttackSpace> readSpace,
            Func<float> chargeDistance,
            Func<Vector3> hitboxSize,
            Func<Vector3> hitboxOffset)
        {
            this.visual = visual;
            this.moveId = moveId;
            this.readSpace = readSpace;
            this.chargeDistance = chargeDistance;
            this.hitboxSize = hitboxSize;
            this.hitboxOffset = hitboxOffset;
        }

        public IAttackIndicator Active { get; set; }

        public IAttackIndicator Lane => this.lane;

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
                this.HideLane();
                return;
            }

            shape.CopyIndicatorZone(0, out var center, out var size);
            if (this.Active == null || !this.Active.IsShowing)
            {
                this.Active = pool.Acquire(this.moveId());
            }

            this.Active.Show(center, size, telegraphDuration, origin, defenseWindowDuration);
            this.ShowLane(pool);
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
            if (this.Active != null && this.Active.IsShowing)
            {
                this.Active.Show(center, size, telegraphDuration, origin, defenseWindowDuration);
            }

            if (this.lane == null)
            {
                return;
            }

            var space = this.readSpace();
            ChargeTelegraphLayout.LanePreview(
                space.BodyPosition,
                space.FacingSign,
                this.chargeDistance(),
                this.hitboxSize(),
                this.hitboxOffset(),
                out var laneCenter,
                out var laneSize);
            this.lane.ShowOuterPreview(laneCenter, laneSize);
        }

        public void OnActiveEnter()
        {
            this.HideLane();
        }

        public void Release()
        {
            this.HideLane();
            this.Active = null;
        }

        private void ShowLane(AttackTelegraphVisual pool)
        {
            this.HideLane();
            var space = this.readSpace();
            ChargeTelegraphLayout.LanePreview(
                space.BodyPosition,
                space.FacingSign,
                this.chargeDistance(),
                this.hitboxSize(),
                this.hitboxOffset(),
                out var center,
                out var size);
            this.lane = pool.AcquireCharge(trackActive: false);
            this.lane.ShowOuterPreview(center, size);
        }

        private void HideLane()
        {
            this.lane?.Hide();
            this.lane = null;
        }
    }
}
