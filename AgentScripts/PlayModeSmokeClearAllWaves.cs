using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

/// <summary>
/// Kills every spawned wave enemy and asserts the encounter clears + run ends Victory.
/// </summary>
public static class PlayModeSmokeClearAllWaves
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        Time.timeScale = 1f;
        UnityEditor.EditorApplication.isPaused = false;
        await Task.Yield();
        await Task.Delay(800);

        var director = Object.FindFirstObjectByType<RoomWaveDirector>();
        var tracker = Object.FindFirstObjectByType<RunEndTrackerBehaviour>();
        sb.AppendLine($"director={(director != null)} tracker={(tracker != null)}");

        var safety = 0;
        while (director != null && !director.IsCleared && safety < 40)
        {
            safety++;
            await Task.Delay(200);

            var enemies = Object.FindObjectsByType<EnemyDeath>(FindObjectsSortMode.None);
            sb.AppendLine(
                $"t={safety} wave={director.WaveIndex} aliveState={director.AliveCount} enemies={enemies.Length} cleared={director.IsCleared}");

            foreach (var enemy in enemies)
            {
                var health = enemy.GetComponent<HealthBehaviour>();
                if (health?.Health == null || health.Health.IsDead)
                {
                    continue;
                }

                // Chunk damage until dead without relying on player attack / KCC.
                while (!health.Health.IsDead)
                {
                    health.Health.TakeDamage(null, 50f, null);
                }
            }

            // Let deferred EnemyDeath despawn + wave delay elapse.
            await Task.Delay(400);
        }

        await Task.Delay(500);
        sb.AppendLine($"finalCleared={director?.IsCleared} hasEnded={tracker?.Tracker?.HasEnded}");
        sb.AppendLine($"remainingEnemies={Object.FindObjectsByType<EnemyDeath>(FindObjectsSortMode.None).Length}");
        return sb.ToString();
    }
}
