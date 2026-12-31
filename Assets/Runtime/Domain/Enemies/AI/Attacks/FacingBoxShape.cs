using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks
{
    /// <summary>
    /// Box whose X offset follows facing. Center is read live so a lunge moves the hit.
    /// </summary>
    public sealed class FacingBoxShape : IAttackHitShape
    {
        private readonly Func<AttackSpace> readSpace;
        private readonly Func<bool> tryFaceTarget;
        private readonly bool scaleOffsetWithFacing;
        private Vector3 hitboxSize;
        private Vector3 hitboxOffset;

        public FacingBoxShape(
            Func<AttackSpace> readSpace,
            Vector3 hitboxSize,
            Vector3 hitboxOffset,
            Func<bool> tryFaceTarget,
            bool scaleOffsetWithFacing = true)
        {
            this.readSpace = readSpace;
            this.hitboxSize = hitboxSize;
            this.hitboxOffset = hitboxOffset;
            this.tryFaceTarget = tryFaceTarget;
            this.scaleOffsetWithFacing = scaleOffsetWithFacing;
        }

        public bool LayoutChanged { get; private set; }

        public int DamageZoneCount => 1;

        public int IndicatorZoneCount => 1;

        public void ApplyTuning(Vector3 size, Vector3 offset)
        {
            this.hitboxSize = size;
            this.hitboxOffset = offset;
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
            var offsetX = this.scaleOffsetWithFacing
                ? space.FacingSign * this.hitboxOffset.x
                : this.hitboxOffset.x;
            center = space.BodyPosition + new Vector3(offsetX, this.hitboxOffset.y, this.hitboxOffset.z);
            size = this.hitboxSize;
        }

        public void CopyIndicatorZone(int index, out Vector3 center, out Vector3 size)
        {
            this.CopyDamageZone(index, out center, out size);
        }
    }
}
