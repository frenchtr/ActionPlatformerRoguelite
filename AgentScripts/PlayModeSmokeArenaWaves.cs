using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using UnityEngine;

public static class PlayModeSmokeArenaWaves
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        await Task.Yield();
        // Wave 1 delay is 0.5s; wait past first spawn.
        await Task.Delay(1200);

        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        var director = Object.FindFirstObjectByType<RoomWaveDirector>();
        var enemies = Object.FindObjectsByType<EnemyPatrolBrain>(FindObjectsSortMode.None);
        var arena = GameObject.Find("FirstArenaLevel");

        sb.AppendLine($"scene={scene}");
        sb.AppendLine($"arena={(arena != null)} director={(director != null)}");
        if (director != null)
        {
            sb.AppendLine(
                $"roomCleared={director.IsCleared} alive={director.AliveCount} waveIndex={director.WaveIndex}");
        }

        sb.AppendLine($"enemyCount={enemies.Length}");
        foreach (var e in enemies.Take(8))
        {
            sb.AppendLine($"  enemy={e.name} pos={e.transform.position.ToString("F2")}");
        }

        return sb.ToString();
    }
}
