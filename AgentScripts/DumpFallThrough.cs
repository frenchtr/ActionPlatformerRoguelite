using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering;
using UnityEngine;

public static class DumpFallThrough
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        var root = Object.FindFirstObjectByType<UIRoot>();
        var offering = Object.FindFirstObjectByType<OfferingScreen>(FindObjectsInactive.Include);
        if (root != null && offering != null && offering.IsVisible) root.Controller.PopOverlay(offering);
        Time.timeScale = 1f;
        UnityEditor.EditorApplication.isPaused = false;

        // Kill wave 0 quickly so wave 1 (5) spawns and can overlap.
        await Task.Delay(800);
        for (var round = 0; round < 8; round++)
        {
            foreach (var e in Object.FindObjectsByType<EnemyDeath>(FindObjectsSortMode.None))
            {
                var h = e.GetComponent<TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.HealthBehaviour>();
                if (h?.Health == null || h.Health.IsDead) continue;
                h.Health.TakeDamage(null, 999f, null);
            }
            await Task.Delay(400);
            var director = Object.FindFirstObjectByType<RoomWaveDirector>();
            var enemies = Object.FindObjectsByType<EnemyPatrolBrain>(FindObjectsSortMode.None);
            sb.AppendLine($"t={round} wave={director?.WaveIndex} alive={director?.AliveCount} enemies={enemies.Length}");
            foreach (var e in enemies)
            {
                var p = e.transform.position;
                sb.AppendLine($"  {e.name} y={p.y:F2} x={p.x:F2} fallen={p.y < -1f}");
            }
            if (director != null && director.WaveIndex >= 1 && enemies.Length >= 5)
            {
                await Task.Delay(1500);
                enemies = Object.FindObjectsByType<EnemyPatrolBrain>(FindObjectsSortMode.None);
                sb.AppendLine("afterSettle:");
                foreach (var e in enemies)
                {
                    var p = e.transform.position;
                    sb.AppendLine($"  {e.name} y={p.y:F2} x={p.x:F2} fallen={p.y < -1f}");
                }
                break;
            }
        }
        return sb.ToString();
    }
}
