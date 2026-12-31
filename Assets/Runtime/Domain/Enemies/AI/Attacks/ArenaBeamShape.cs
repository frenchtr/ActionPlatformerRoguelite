using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks
{
    /// <summary>
    /// Horizontal beam from the body to the facing arena wall.
    /// </summary>
    public sealed class ArenaBeamShape : IAttackHitShape
    {
        private readonly Func<AttackSpace> readSpace;
        private readonly Func<bool> tryFaceTarget;
        private float beamHeight;
        private float beamThickness;
        private float beamDepth;

        public ArenaBeamShape(
            Func<AttackSpace> readSpace,
            float beamHeight,
            float beamThickness,
            float beamDepth,
            Func<bool> tryFaceTarget)
        {
            this.readSpace = readSpace;
            this.beamHeight = beamHeight;
            this.beamThickness = beamThickness;
            this.beamDepth = beamDepth;
            this.tryFaceTarget = tryFaceTarget;
        }

        public bool LayoutChanged { get; private set; }

        public int DamageZoneCount => 1;

        public int IndicatorZoneCount => 1;

        public void ApplyTuning(float height, float thickness, float depth)
        {
            this.beamHeight = height;
            this.beamThickness = thickness;
            this.beamDepth = depth;
        }

        public void Begin()
        {
            this.LayoutChanged = true;
        }

        public void TickTelegraph(bool canTrackPlayer)
        {
            this.LayoutChanged = canTrackPlayer && this.tryFaceTarget != null && this.tryFaceTarget();
        }

        public void CopyDamageZone(int index, out Vector3 center, out Vector3 size)
        {
            var space = this.readSpace();
            var length = 14f;
            if (space.HasArena)
            {
                var wallX = space.FacingSign > 0 ? space.ArenaMaxX : space.ArenaMinX;
                length = Mathf.Abs(wallX - space.BodyPosition.x) + space.ArenaEdgeMargin;
            }

            size = new Vector3(Mathf.Max(4f, length), this.beamThickness, this.beamDepth);
            center = space.BodyPosition
                + (Vector3.right * space.FacingSign * (size.x * 0.5f))
                + (Vector3.up * this.beamHeight);
        }

        public void CopyIndicatorZone(int index, out Vector3 center, out Vector3 size)
        {
            this.CopyDamageZone(index, out center, out size);
        }
    }
}
