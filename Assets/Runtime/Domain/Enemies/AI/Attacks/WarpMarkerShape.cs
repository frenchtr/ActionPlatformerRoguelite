using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks
{
    /// <summary>
    /// Destination marker behind the player, clamped to the arena. No damage volume.
    /// </summary>
    public sealed class WarpMarkerShape : IAttackHitShape
    {
        private readonly Func<AttackSpace> readSpace;
        private Vector3 markerSize;
        private float behindOffset;
        private float destinationX;

        public WarpMarkerShape(Func<AttackSpace> readSpace, Vector3 markerSize, float behindOffset)
        {
            this.readSpace = readSpace;
            this.markerSize = markerSize;
            this.behindOffset = behindOffset;
        }

        public float DestinationX => this.destinationX;

        public bool LayoutChanged { get; private set; }

        public int DamageZoneCount => 0;

        public int IndicatorZoneCount => 1;

        public void ApplyTuning(Vector3 size, float offset)
        {
            this.markerSize = size;
            this.behindOffset = offset;
        }

        public void Begin()
        {
            this.destinationX = this.ComputeX(this.readSpace());
            this.LayoutChanged = true;
        }

        public void TickTelegraph(bool canTrackPlayer)
        {
            this.LayoutChanged = false;
            if (!canTrackPlayer)
            {
                return;
            }

            this.destinationX = this.ComputeX(this.readSpace());
            this.LayoutChanged = true;
        }

        public void CopyDamageZone(int index, out Vector3 center, out Vector3 size)
        {
            center = default;
            size = default;
        }

        public void CopyIndicatorZone(int index, out Vector3 center, out Vector3 size)
        {
            var space = this.readSpace();
            center = new Vector3(
                this.destinationX,
                space.BodyPosition.y + (this.markerSize.y * 0.5f),
                space.BodyPosition.z);
            size = this.markerSize;
        }

        private float ComputeX(AttackSpace space)
        {
            if (!space.HasTarget)
            {
                return space.BodyPosition.x;
            }

            var direction = space.TargetPosition.x >= space.BodyPosition.x ? 1f : -1f;
            var raw = space.TargetPosition.x + (direction * this.behindOffset);
            if (space.HasArena)
            {
                return Mathf.Clamp(raw, space.ArenaMinX, space.ArenaMaxX);
            }

            return raw;
        }
    }
}
