using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs
{
    /// <summary>
    /// Who is around the player right now. Dead combatants do not count.
    /// </summary>
    public readonly struct IntensityFieldSample
    {
        public int SurroundingEnemies { get; init; }

        public bool EliteOrBossPresent { get; init; }

        public bool HasNearest { get; init; }

        public float NearestDistance { get; init; }

        public float NearestOffsetX { get; init; }
    }

    public static class IntensityField
    {
        public static bool IsWithin(Vector3 origin, Vector3 point, float radius)
        {
            if (radius <= 0f)
            {
                return false;
            }

            return (point - origin).sqrMagnitude <= radius * radius;
        }

        public static int CountWithin(Vector3 origin, float radius, Vector3[] points)
        {
            if (points == null || radius <= 0f)
            {
                return 0;
            }

            var count = 0;
            for (var i = 0; i < points.Length; i++)
            {
                if (IsWithin(origin, points[i], radius))
                {
                    count++;
                }
            }

            return count;
        }

        public static IntensityFieldSample Measure(Transform player, float radius)
        {
            if (player == null)
            {
                return default;
            }

            return Measure(player.position, radius);
        }

        public static IntensityFieldSample Measure(Vector3 playerPosition, float radius)
        {
            var surrounding = 0;
            var eliteOrBoss = false;
            var bestSqr = float.PositiveInfinity;
            var bestOffset = Vector3.zero;
            var radiusSqr = radius > 0f ? radius * radius : 0f;

            var enemies = Object.FindObjectsByType<EnemyDeath>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (var i = 0; i < enemies.Length; i++)
            {
                var enemy = enemies[i];
                if (!IsLiving(enemy))
                {
                    continue;
                }

                ConsiderNearest(playerPosition, enemy.transform.position, ref bestSqr, ref bestOffset);
                if (radiusSqr > 0f && (enemy.transform.position - playerPosition).sqrMagnitude <= radiusSqr)
                {
                    surrounding++;
                }
            }

            var bosses = Object.FindObjectsByType<BossMarker>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (var i = 0; i < bosses.Length; i++)
            {
                var boss = bosses[i];
                if (!IsLiving(boss))
                {
                    continue;
                }

                eliteOrBoss = true;
                ConsiderNearest(playerPosition, boss.transform.position, ref bestSqr, ref bestOffset);
                if (boss.GetComponent<EnemyDeath>() == null
                    && radiusSqr > 0f
                    && (boss.transform.position - playerPosition).sqrMagnitude <= radiusSqr)
                {
                    surrounding++;
                }
            }

            var elites = Object.FindObjectsByType<EliteMarker>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (var i = 0; i < elites.Length; i++)
            {
                var elite = elites[i];
                if (!IsLiving(elite))
                {
                    continue;
                }

                eliteOrBoss = true;
                ConsiderNearest(playerPosition, elite.transform.position, ref bestSqr, ref bestOffset);
            }

            var hasNearest = bestSqr < float.PositiveInfinity;
            return new IntensityFieldSample
            {
                SurroundingEnemies = surrounding,
                EliteOrBossPresent = eliteOrBoss,
                HasNearest = hasNearest,
                NearestDistance = hasNearest ? Mathf.Sqrt(bestSqr) : 0f,
                NearestOffsetX = hasNearest ? bestOffset.x : 0f,
            };
        }

        private static void ConsiderNearest(Vector3 origin, Vector3 point, ref float bestSqr, ref Vector3 bestOffset)
        {
            var offset = point - origin;
            var sqr = offset.sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                bestOffset = offset;
            }
        }

        private static bool IsLiving(Component combatant)
        {
            if (combatant == null)
            {
                return false;
            }

            var health = combatant.GetComponent<HealthBehaviour>()
                ?? combatant.GetComponentInParent<HealthBehaviour>();
            if (health == null || health.Health == null)
            {
                return true;
            }

            return !health.Health.IsDead;
        }
    }
}
