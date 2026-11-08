using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Evenly spaces wave spawns across a band so KCC capsules do not overlap and eject through the floor.
    /// </summary>
    public static class WaveSpawnLayout
    {
        public const float DefaultMinSpacing = 1.25f;
        public const float DefaultSpawnLift = 0.05f;

        public static Vector3[] BuildPositions(Transform[] spawnPoints, int count, float minSpacing = DefaultMinSpacing, float spawnLift = DefaultSpawnLift)
        {
            if (spawnPoints == null || spawnPoints.Length == 0 || count <= 0)
            {
                return System.Array.Empty<Vector3>();
            }

            var minX = spawnPoints[0].position.x;
            var maxX = minX;
            var y = spawnPoints[0].position.y + spawnLift;
            var z = spawnPoints[0].position.z;

            for (var i = 1; i < spawnPoints.Length; i++)
            {
                var p = spawnPoints[i].position;
                if (p.x < minX)
                {
                    minX = p.x;
                }

                if (p.x > maxX)
                {
                    maxX = p.x;
                }
            }

            var neededWidth = (count - 1) * minSpacing;
            if (maxX - minX < neededWidth)
            {
                var center = (minX + maxX) * 0.5f;
                minX = center - neededWidth * 0.5f;
                maxX = center + neededWidth * 0.5f;
            }

            var positions = new Vector3[count];
            for (var i = 0; i < count; i++)
            {
                var t = count == 1 ? 0.5f : i / (float)(count - 1);
                positions[i] = new Vector3(Mathf.Lerp(minX, maxX, t), y, z);
            }

            return positions;
        }
    }
}
