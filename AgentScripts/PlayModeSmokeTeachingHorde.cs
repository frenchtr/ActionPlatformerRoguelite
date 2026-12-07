using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

/// <summary>
/// PlayMode smoke: after Gameplay boot, TeachingHorde is in the preload window
/// and stays dormant until unlocked (preceding Gate / UnlockInhabitants).
/// unity command script run --file AgentScripts/PlayModeSmokeTeachingHorde.cs --entry PlayModeSmokeTeachingHorde.Run
/// </summary>
public static class PlayModeSmokeTeachingHorde
{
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

        // Gameplay boot already kicks EnsureChainPreparedAsync when Hub is present.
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
            var hubModule = Object.FindObjectsByType<LevelModule>(FindObjectsSortMode.None)
                .FirstOrDefault(m => m != null
                    && m.GetComponent<RoomModule>() is { RoomType: RoomType.Home });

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

        var room = Object.FindObjectsByType<RoomModule>(FindObjectsSortMode.None)
            .FirstOrDefault(r => r != null && r.gameObject.scene.name == TeachingWaveConfig.SceneName);

        log.AppendLine(
            $"prefetched dormant={director.IsDormant} hasBegun={director.HasBegun} " +
            $"alive={director.AliveCount} unlocked={room != null && room.InhabitantsUnlocked}");

        if (!director.IsDormant || director.HasBegun || director.AliveCount != 0)
        {
            throw new System.InvalidOperationException(
                "TeachingHorde must stay dormant while prefetched (before Gate unlock).");
        }

        if (room == null)
        {
            throw new System.InvalidOperationException("Room missing in TeachingHorde.");
        }

        room.UnlockInhabitants();

        var deadline = Time.realtimeSinceStartup + 6f;
        while (Time.realtimeSinceStartup < deadline && director.AliveCount < TeachingWaveConfig.EnemyCount)
        {
            await Task.Delay(100);
        }

        log.AppendLine(
            $"afterUnlock cleared={director.IsCleared} endless={director.EndlessMode} " +
            $"alive={director.AliveCount} wave={director.WaveIndex} dormant={director.IsDormant}");

        if (director.EndlessMode)
        {
            throw new System.InvalidOperationException("Teaching wave must not be endless.");
        }

        if (director.IsDormant || director.AliveCount != TeachingWaveConfig.EnemyCount)
        {
            throw new System.InvalidOperationException(
                $"Expected wake with {TeachingWaveConfig.EnemyCount} alive enemies, " +
                $"got dormant={director.IsDormant} alive={director.AliveCount}.");
        }

        return log.ToString().TrimEnd();
    }

    /// <summary>Editor helper: open Gameplay (loads Hub additively) for the smoke.</summary>
    public static string OpenScenes()
    {
        EditorSceneManager.OpenScene(GameplayPath, OpenSceneMode.Single);
        return "Opened Gameplay.";
    }
}
