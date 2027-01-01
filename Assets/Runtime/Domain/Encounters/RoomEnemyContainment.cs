using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Kills enemies that leave the solid bounds of the room they spawned in.
    /// The chain-wide kill shell still covers falls off the whole run. This closes
    /// the gap where a combatant walks into the next module and keeps the room from clearing.
    /// </summary>
    public sealed class RoomEnemyContainment : MonoBehaviour, IDamageSource
    {
        public const float EscapeMargin = 1.5f;

        public static RoomEnemyContainment EnsureExists(Transform parent)
        {
            if (parent != null)
            {
                var existing = parent.GetComponentInChildren<RoomEnemyContainment>(true);
                if (existing != null)
                {
                    existing.gameObject.SetActive(true);
                    return existing;
                }
            }

            var host = new GameObject(nameof(RoomEnemyContainment));
            if (parent != null)
            {
                host.transform.SetParent(parent, false);
            }

            return host.AddComponent<RoomEnemyContainment>();
        }

        /// <summary>
        /// True when <paramref name="position"/> is farther than <paramref name="margin"/>
        /// outside <paramref name="roomBounds"/> on any axis.
        /// </summary>
        public static bool HasEscaped(Bounds roomBounds, Vector3 position, float margin = EscapeMargin)
        {
            var min = roomBounds.min;
            var max = roomBounds.max;
            return position.x < min.x - margin
                || position.x > max.x + margin
                || position.y < min.y - margin
                || position.y > max.y + margin
                || position.z < min.z - margin
                || position.z > max.z + margin;
        }

        public static void Sweep(IDamageSource source)
        {
            var modules = Object.FindObjectsByType<LevelModule>(FindObjectsSortMode.None);
            var enemies = Object.FindObjectsByType<EnemyDeath>(FindObjectsSortMode.None);
            for (var enemyIndex = 0; enemyIndex < enemies.Length; enemyIndex++)
            {
                var enemy = enemies[enemyIndex];
                if (enemy == null || !HasLeftItsRooms(enemy, modules))
                {
                    continue;
                }

                TryKill(enemy, source);
            }
        }

        private void FixedUpdate()
        {
            Sweep(this);
        }

        /// <summary>
        /// An enemy has left its room when every non-parked module in its scene has
        /// solid bounds and the enemy is outside all of them. One module per streamed
        /// scene is the usual case. A scene with only parked modules is ignored.
        /// </summary>
        private static bool HasLeftItsRooms(EnemyDeath enemy, LevelModule[] modules)
        {
            var scene = enemy.gameObject.scene;
            var position = enemy.transform.position;
            var sawBounds = false;
            for (var i = 0; i < modules.Length; i++)
            {
                var module = modules[i];
                if (module == null
                    || module.gameObject.scene != scene
                    || LevelModuleSolidBounds.IsParked(module)
                    || !LevelModuleSolidBounds.TryGet(module, out var bounds))
                {
                    continue;
                }

                sawBounds = true;
                if (!HasEscaped(bounds, position))
                {
                    return false;
                }
            }

            return sawBounds;
        }

        private static void TryKill(EnemyDeath enemy, IDamageSource source)
        {
            if (!enemy.TryGetComponent<HealthBehaviour>(out var healthBehaviour))
            {
                return;
            }

            var health = healthBehaviour.Health;
            if (health == null || health.IsDead || health.IsInvulnerable)
            {
                return;
            }

            Debug.Log($"[RoomEnemyContainment] {enemy.name} left its room and was killed.", enemy);
            health.TakeDamage(source, health.Current.Value + 1f, DamageTypes.Physical);
        }
    }
}
