using TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Who is around the player right now. Dead combatants do not count.
    /// </summary>
    public readonly struct IntensityFieldSample
    {
        public int SurroundingEnemies { get; init; }

        public bool EliteOrBossPresent { get; init; }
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
            var enemies = Object.FindObjectsByType<EnemyDeath>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (var i = 0; i < enemies.Length; i++)
            {
                var enemy = enemies[i];
                if (!IsLiving(enemy))
                {
                    continue;
                }

                if (IsWithin(playerPosition, enemy.transform.position, radius))
                {
                    surrounding++;
                }
            }

            var eliteOrBoss = false;
            var bosses = Object.FindObjectsByType<BossMarker>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (var i = 0; i < bosses.Length; i++)
            {
                var boss = bosses[i];
                if (!IsLiving(boss))
                {
                    continue;
                }

                eliteOrBoss = true;
                if (boss.GetComponent<EnemyDeath>() == null
                    && IsWithin(playerPosition, boss.transform.position, radius))
                {
                    surrounding++;
                }
            }

            var elites = Object.FindObjectsByType<EliteMarker>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (var i = 0; i < elites.Length; i++)
            {
                if (IsLiving(elites[i]))
                {
                    eliteOrBoss = true;
                    break;
                }
            }

            return new IntensityFieldSample
            {
                SurroundingEnemies = surrounding,
                EliteOrBossPresent = eliteOrBoss,
            };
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
