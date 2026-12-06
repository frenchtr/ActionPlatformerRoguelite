using System;
using UnityEngine;
using Random = System.Random;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Picks a random subset of designer-placed spawn points. Each point is used at most once in a wave.
    /// </summary>
    public static class WaveSpawnLayout
    {
        /// <summary>
        /// How far apart spawn points should sit so KCC capsules do not overlap. Selection does not move
        /// an enemy off its point; the level keeps this spacing.
        /// </summary>
        public const float DefaultMinSpacing = 1.25f;

        public const float DefaultSpawnLift = 0.05f;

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
        /// Chooses up to <paramref name="count"/> distinct points. Extra requests are dropped.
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

            var take = Math.Min(count, validCount);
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
