using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks
{
    /// <summary>
    /// One box anchored in the world. Tracks a target X until the shell stops allowing it.
    /// </summary>
    public sealed class AnchoredBoxShape : IAttackHitShape
    {
        private readonly Func<AttackSpace> readSpace;
        private readonly Func<bool> trackingBlocked;
        private Vector3 size;
        private float height;
        private Vector3 center;

        public AnchoredBoxShape(
            Func<AttackSpace> readSpace,
            Vector3 size,
            float height,
            Func<bool> trackingBlocked = null)
        {
            this.readSpace = readSpace;
            this.size = size;
            this.height = height;
            this.trackingBlocked = trackingBlocked;
        }

        public Vector3 Center => this.center;

        public bool LayoutChanged { get; private set; }

        public int DamageZoneCount => 1;

        public int IndicatorZoneCount => 1;

        public void ApplyTuning(Vector3 boxSize, float boxHeight)
        {
            this.size = boxSize;
            this.height = boxHeight;
        }

        public void Begin()
        {
            var space = this.readSpace();
            var x = space.HasTarget ? space.TargetPosition.x : space.BodyPosition.x;
            this.center = this.Compute(x, space);
            this.LayoutChanged = true;
        }

        public void TickTelegraph(bool canTrackPlayer)
        {
            this.LayoutChanged = false;
            if (this.trackingBlocked != null && this.trackingBlocked())
            {
                return;
            }

            if (!canTrackPlayer)
            {
                return;
            }

            var space = this.readSpace();
            if (!space.HasTarget)
            {
                return;
            }

            this.center = this.Compute(space.TargetPosition.x, space);
            this.LayoutChanged = true;
        }

        public void CopyDamageZone(int index, out Vector3 zoneCenter, out Vector3 zoneSize)
        {
            zoneCenter = this.center;
            zoneSize = this.size;
        }

        public void CopyIndicatorZone(int index, out Vector3 zoneCenter, out Vector3 zoneSize)
        {
            this.CopyDamageZone(index, out zoneCenter, out zoneSize);
        }

        private Vector3 Compute(float x, AttackSpace space)
        {
            if (space.HasArena)
            {
                x = Mathf.Clamp(x, space.ArenaMinX, space.ArenaMaxX);
            }

            return new Vector3(x, space.BodyPosition.y + this.height, space.BodyPosition.z);
        }
    }
}
