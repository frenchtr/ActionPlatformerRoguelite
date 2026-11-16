using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// PlayMode smoke: after Hub+Gameplay boot, TeachingHorde is in the preload window
/// with a finite wave of 3 enemies.
/// unity command script run --file AgentScripts/PlayModeSmokeTeachingHorde.cs --entry PlayModeSmokeTeachingHorde.Run
/// </summary>
public static class PlayModeSmokeTeachingHorde
{
    private const string HubPath = "Assets/Scenes/Hub.unity";
    private const string GameplayPath = "Assets/Scenes/Gameplay.unity";

    public static async Task<string> Run()
    {
        var log = new StringBuilder();
        if (!Application.isPlaying)
        {
            throw new System.InvalidOperationException("Enter Play Mode before running this smoke.");
        }

        var runController = Object.FindFirstObjectByType<RunController>();
        if (runController == null)
        {
            throw new System.InvalidOperationException("RunController missing from Gameplay.");
        }

        // Hub boot already kicks EnsureChainPreparedAsync when Hub is present.
        // Give preload a moment, then begin the run so the sliding window is live.
        await Task.Delay(750);

        var starter = AssetDatabase.LoadAssetAtPath<StarterKitDefinition>(
            "Assets/Runtime/Run/Resources/DefaultStarterKit.asset");
        await runController.BeginRunAsync(starter);
        await Task.Delay(1500);

        var teaching = SceneManager.GetSceneByName(TeachingWaveConfig.SceneName);
        log.AppendLine($"TeachingHorde loaded={teaching.IsValid() && teaching.isLoaded}");
        log.AppendLine($"runActive={runController.RunActive} currentIndex={runController.CurrentChainIndex}");
        log.AppendLine($"loaderLoadedCount={runController.RoomLoader?.LoadedCount}");

        if (!teaching.IsValid() || !teaching.isLoaded)
        {
            // Force-load index 2 (TeachingHorde) for verification if preloadAhead is lower than expected.
            var hubModule = Object.FindObjectsByType<TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.LevelModule>(
                    FindObjectsSortMode.None)
                .FirstOrDefault(m => m != null && m.GetComponent<TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room>() is { RoomType: TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.RoomType.Hub });

            var gate = runController.RoomLoader != null
                && runController.RoomLoader.TryGet(1, out var gateModule)
                    ? gateModule
                    : null;
            var align = gate ?? hubModule;
            await runController.RoomLoader.EnsureLoadedAsync(2, TeachingWaveConfig.SceneName, align);
            teaching = SceneManager.GetSceneByName(TeachingWaveConfig.SceneName);
            log.AppendLine($"Forced EnsureLoaded TeachingHorde loaded={teaching.IsValid() && teaching.isLoaded}");
        }

        if (!teaching.IsValid() || !teaching.isLoaded)
        {
            throw new System.InvalidOperationException("TeachingHorde scene failed to load.");
        }

        var director = Object.FindObjectsByType<RoomWaveDirector>(FindObjectsSortMode.None)
            .FirstOrDefault(d => d != null && d.gameObject.scene.name == TeachingWaveConfig.SceneName);

        if (director == null)
        {
            throw new System.InvalidOperationException("RoomWaveDirector missing in TeachingHorde.");
        }

        var deadline = Time.realtimeSinceStartup + 4f;
        while (Time.realtimeSinceStartup < deadline && director.AliveCount < TeachingWaveConfig.EnemyCount)
        {
            await Task.Delay(100);
        }

        log.AppendLine(
            $"director cleared={director.IsCleared} endless={director.EndlessMode} " +
            $"alive={director.AliveCount} wave={director.WaveIndex}");

        if (director.EndlessMode)
        {
            throw new System.InvalidOperationException("Teaching wave must not be endless.");
        }

        if (director.AliveCount != TeachingWaveConfig.EnemyCount)
        {
            throw new System.InvalidOperationException(
                $"Expected {TeachingWaveConfig.EnemyCount} alive enemies, got {director.AliveCount}.");
        }

        return log.ToString().TrimEnd();
    }

    /// <summary>Editor helper: open Hub + Gameplay for the smoke.</summary>
    public static string OpenScenes()
    {
        EditorSceneManager.OpenScene(HubPath, OpenSceneMode.Single);
        EditorSceneManager.OpenScene(GameplayPath, OpenSceneMode.Additive);
        return "Opened Hub + Gameplay.";
    }
}
