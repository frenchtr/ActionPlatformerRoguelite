using System;
using UnityEngine;
using Random = System.Random;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Picks a random subset of designer-placed spawn points. Each point is used at most once.
    /// A wave occupies at most <see cref="MaxUsePercent"/> of the points. A smaller wave keeps its
    /// authored count, so the low end of the 30–60% band is a layout target, not a fill-in.
    /// Points that are not chosen stay empty.
    /// </summary>
    public static class WaveSpawnLayout
    {
        /// <summary>
        /// How far apart spawn points should sit so KCC capsules do not overlap. Selection does not move
        /// an enemy off its point; the level keeps this spacing.
        /// </summary>
        public const float DefaultMinSpacing = 1.25f;

        public const float DefaultSpawnLift = 0.05f;

        /// <summary>Design target for the spare points a wave leaves empty. Smaller waves are not padded up.</summary>
        public const int MinUsePercent = 30;

        /// <summary>Largest share of the placed points one wave may occupy.</summary>
        public const int MaxUsePercent = 60;

        public readonly struct SpawnPose
        {
            public SpawnPose(Vector3 position, Quaternion rotation)
            {
                this.Position = position;
                this.Rotation = rotation;
            }

            public Vector3 Position { get; }

            public Quaternion Rotation { get; }
        }

        /// <summary>
        /// How many enemies to spawn from <paramref name="pointCount"/> points when the wave asked
        /// for <paramref name="requested"/>. Never more than <see cref="MaxUsePercent"/> of the points.
        /// A lone point still yields one enemy, because that is the only place anything can appear.
        /// </summary>
        public static int ResolveCount(int requested, int pointCount)
        {
            if (requested <= 0 || pointCount <= 0)
            {
                return 0;
            }

            var cap = (pointCount * MaxUsePercent) / 100;
            if (cap < 1)
            {
                cap = 1;
            }

            if (cap > pointCount)
            {
                cap = pointCount;
            }

            return Math.Min(requested, cap);
        }

        /// <summary>
        /// Chooses a distinct subset of the points. The subset is <paramref name="count"/>, or the
        /// <see cref="MaxUsePercent"/> cap when the wave is larger than that.
        /// </summary>
        public static SpawnPose[] Select(
            Transform[] spawnPoints,
            int count,
            Random random,
            float spawnLift = DefaultSpawnLift)
        {
            if (spawnPoints == null || spawnPoints.Length == 0 || count <= 0)
            {
                return Array.Empty<SpawnPose>();
            }

            random ??= new Random();

            var valid = new int[spawnPoints.Length];
            var validCount = 0;
            for (var i = 0; i < spawnPoints.Length; i++)
            {
                if (spawnPoints[i] == null)
                {
                    continue;
                }

                valid[validCount] = i;
                validCount++;
            }

            if (validCount == 0)
            {
                return Array.Empty<SpawnPose>();
            }

            var take = ResolveCount(count, validCount);
            for (var i = 0; i < take; i++)
            {
                var swap = i + random.Next(validCount - i);
                var hold = valid[i];
                valid[i] = valid[swap];
                valid[swap] = hold;
            }

            var poses = new SpawnPose[take];
            for (var i = 0; i < take; i++)
            {
                var point = spawnPoints[valid[i]];
                var position = point.position;
                position.y += spawnLift;
                poses[i] = new SpawnPose(position, point.rotation);
            }

            return poses;
        }
    }
}
