#if UNITY_EDITOR
using System.IO;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Play-mode capture: enter Horde_01, wait for first wave, save a Game view PNG.
/// unity command script run --file AgentScripts/CaptureHordeWaveScreenshot.cs --entry CaptureHordeWaveScreenshot.Run
/// </summary>
public static class CaptureHordeWaveScreenshot
{
    private const string PngPath = "/opt/cursor/artifacts/apr15-horde-01-wave.png";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.isPlaying = false;
        }

        EditorSceneManager.OpenScene("Assets/Scenes/Hub.unity", OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
        EditorApplication.delayCall += () => _ = CaptureAsync();
        return "capture scheduled";
    }

    private static async Task CaptureAsync()
    {
        try
        {
            for (var i = 0; i < 120 && !EditorApplication.isPlaying; i++)
            {
                await Task.Delay(50);
            }

            await Task.Delay(1000);
            var run = Object.FindAnyObjectByType<RunController>();
            var motor = Object.FindAnyObjectByType<CharacterMovementController>();
            if (motor != null)
            {
                motor.transform.position = new Vector3(0f, 1f, 0f);
                if (motor.TryGetComponent<KinematicCharacterController.KinematicCharacterMotor>(out var kcc))
                {
                    kcc.SetPosition(new Vector3(0f, 1f, 0f));
                }
            }

            if (run != null && !run.RunActive)
            {
                await run.BeginRunAsync(null);
            }

            await Task.Delay(2500);

            LevelModule horde = null;
            for (var i = 0; i < 80; i++)
            {
                horde = FindModuleInScene("Horde_01");
                if (horde != null)
                {
                    break;
                }

                await Task.Delay(100);
            }

            if (horde != null && motor != null)
            {
                var pos = horde.transform.position + Vector3.up;
                motor.transform.position = pos;
                if (motor.TryGetComponent<KinematicCharacterController.KinematicCharacterMotor>(out var kcc))
                {
                    kcc.SetPosition(pos);
                }
            }

            RoomWaveDirector director = null;
            for (var i = 0; i < 60; i++)
            {
                director = Object.FindAnyObjectByType<RoomWaveDirector>();
                if (director != null && director.HasBegun && director.AliveCount > 0)
                {
                    break;
                }

                await Task.Delay(100);
            }

            await Task.Delay(500);
            Directory.CreateDirectory(Path.GetDirectoryName(PngPath)!);
            ScreenCapture.CaptureScreenshot(PngPath);
            await Task.Delay(500);
            Debug.Log($"[CaptureHordeWaveScreenshot] saved {PngPath} begun={director?.HasBegun} alive={director?.AliveCount}");
        }
        finally
        {
            EditorApplication.isPlaying = false;
        }
    }

    private static LevelModule FindModuleInScene(string sceneName)
    {
        for (var i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded || scene.name != sceneName)
            {
                continue;
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                var mod = root.GetComponent<LevelModule>() ?? root.GetComponentInChildren<LevelModule>(true);
                if (mod != null)
                {
                    return mod;
                }
            }
        }

        return null;
    }
}
#endif
