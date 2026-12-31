using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks
{
    /// <summary>
    /// Many slam boxes. Only zone 0 tracks the player. The others stay in their arena slots.
    /// </summary>
    public sealed class BarrageShape : IAttackHitShape
    {
        private readonly Func<AttackSpace> readSpace;
        private readonly Func<float> nextRandom;
        private Vector3 zoneSize;
        private float height;
        private int count = 4;
        private float[] zoneXs = Array.Empty<float>();

        public BarrageShape(Func<AttackSpace> readSpace, Vector3 zoneSize, float height, Func<float> nextRandom)
        {
            this.readSpace = readSpace;
            this.zoneSize = zoneSize;
            this.height = height;
            this.nextRandom = nextRandom;
        }

        public bool LayoutChanged { get; private set; }

        public int DamageZoneCount => this.zoneXs.Length;

        public int IndicatorZoneCount => this.zoneXs.Length;

        public int ZoneCount => this.zoneXs.Length;

        public void ApplyTuning(Vector3 size, float slamHeight, int zoneCount)
        {
            this.zoneSize = size;
            this.height = slamHeight;
            this.count = Mathf.Max(1, zoneCount);
        }

        public float ZoneX(int index)
        {
            return this.zoneXs[index];
        }

        public void Begin()
        {
            var space = this.readSpace();
            var minX = space.HasArena ? space.ArenaMinX : space.BodyPosition.x - 12f;
            var maxX = space.HasArena ? space.ArenaMaxX : space.BodyPosition.x + 12f;
            var playerX = space.HasTarget ? space.TargetPosition.x : space.BodyPosition.x;
            this.zoneXs = BarrageLayout.Build(minX, maxX, this.count, playerX, this.nextRandom);
            this.LayoutChanged = true;
        }

        public void TickTelegraph(bool canTrackPlayer)
        {
            this.LayoutChanged = false;
            if (!canTrackPlayer || this.zoneXs.Length == 0)
            {
                return;
            }

            var space = this.readSpace();
            if (!space.HasTarget)
            {
                return;
            }

            var minX = space.HasArena ? space.ArenaMinX : space.BodyPosition.x - 12f;
            var maxX = space.HasArena ? space.ArenaMaxX : space.BodyPosition.x + 12f;
            this.zoneXs[0] = Mathf.Clamp(space.TargetPosition.x, minX, maxX);
            this.LayoutChanged = true;
        }

        public void CopyDamageZone(int index, out Vector3 center, out Vector3 size)
        {
            var space = this.readSpace();
            center = new Vector3(this.zoneXs[index], space.BodyPosition.y + this.height, space.BodyPosition.z);
            size = this.zoneSize;
        }

        public void CopyIndicatorZone(int index, out Vector3 center, out Vector3 size)
        {
            this.CopyDamageZone(index, out center, out size);
        }
    }
}
