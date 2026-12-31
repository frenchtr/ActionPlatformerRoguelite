using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies
{
    /// <summary>
    /// Enemies owner. Living spawned enemies.
    /// </summary>
    public sealed class EnemiesOwner : IEnemies
    {
        public static readonly EnemiesOwner Shared = new();

        public int LivingCount
        {
            get
            {
                var enemies = Object.FindObjectsByType<EnemyDeath>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                var living = 0;
                for (var i = 0; i < enemies.Length; i++)
                {
                    var enemy = enemies[i];
                    if (enemy == null)
                    {
                        continue;
                    }

                    var health = enemy.GetComponent<HealthBehaviour>();
                    if (health != null && health.Health != null && health.Health.IsDead)
                    {
                        continue;
                    }

                    living++;
                }

                return living;
            }
        }
    }
}
