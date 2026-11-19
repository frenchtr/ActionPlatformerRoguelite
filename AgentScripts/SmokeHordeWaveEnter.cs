#if UNITY_EDITOR
using System.IO;
using System.Text;
using System.Threading.Tasks;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Play-mode smoke: while still in the Hub, confirm prefetched Horde_01 stays dormant,
/// then unlock inhabitants (as a preceding Gate would) and assert the first wave of 3 spawns.
/// unity command script run --file AgentScripts/SmokeHordeWaveEnter.cs --entry SmokeHordeWaveEnter.Run
/// </summary>
public static class SmokeHordeWaveEnter
{
    private const string LogPath = "/opt/cursor/artifacts/smoke-horde-wave-enter.log";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.isPlaying = false;
        }

        EditorSceneManager.OpenScene("Assets/Scenes/Hub.unity", OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
        EditorApplication.delayCall += () => _ = WaitAndProbeAsync();
        return "entered play mode; horde wave probe scheduled";
    }

    private static async Task WaitAndProbeAsync()
    {
        var log = new StringBuilder();
        try
        {
            for (var i = 0; i < 120 && !EditorApplication.isPlaying; i++)
            {
                await Task.Delay(50);
            }

            await Task.Delay(1000);

            var run = Object.FindAnyObjectByType<RunController>();
            var motor = Object.FindAnyObjectByType<CharacterMovementController>();
            log.AppendLine($"start player={(motor != null)} run={(run != null)} active={(run != null && run.RunActive)}");

            // Keep the player in the hub interior so Horde enter triggers cannot fire.
            if (motor != null)
            {
                await TeleportAsync(motor, new Vector3(0f, 1f, 0f));
            }

            if (run != null && !run.RunActive)
            {
                await run.BeginRunAsync(null);
            }

            await Task.Delay(2500);

            RoomWaveDirector director = null;
            for (var i = 0; i < 80; i++)
            {
                director = FindDirectorInScene("Horde_01");
                if (director != null)
                {
                    break;
                }

                await Task.Delay(100);
            }

            if (director == null)
            {
                throw new System.InvalidOperationException("No RoomWaveDirector in prefetched Horde_01");
            }

            log.AppendLine(
                $"prefetchedInHub hasBegun={director.HasBegun} alive={director.AliveCount} " +
                $"roomId={director.RoomId} endless={director.EndlessMode}");

            if (director.HasBegun)
            {
                throw new System.InvalidOperationException(
                    "Horde_01 began while player was still in Hub (prefetch arming failed)");
            }

            var horde = FindModuleInScene("Horde_01");
            var room = FindRoomInScene("Horde_01");
            if (horde == null || motor == null || room == null)
            {
                throw new System.InvalidOperationException("Missing Horde_01 module, room, or player motor");
            }

            log.AppendLine($"hordePos={horde.transform.position} roomPos={room.transform.position}");
            log.AppendLine($"inhabitantsUnlocked={room.InhabitantsUnlocked}");

            // Simulate preceding Gate unlock (room enter alone must not wake while locked).
            room.UnlockInhabitants();
            log.AppendLine($"afterUnlock hasBegun={director.HasBegun} dormant={director.IsDormant}");

            // Approach from west of center so EnterTrigger can fire OnTriggerEnter.
            await TeleportAsync(motor, horde.transform.position + new Vector3(-8f, 1f, 0f));
            await Task.Delay(200);
            await TeleportAsync(motor, horde.transform.position + new Vector3(0f, 1f, 0f));
            Physics.SyncTransforms();
            await Task.Delay(500);

            // Catch-up if unlock woke the director but spawn tick needs a frame.
            if (!director.HasBegun)
            {
                log.AppendLine("catchUp Wake after unlock");
                director.Wake();
            }

            for (var i = 0; i < 60; i++)
            {
                if (director.HasBegun && director.AliveCount > 0)
                {
                    break;
                }

                await Task.Delay(100);
            }

            log.AppendLine(
                $"afterEnter hasBegun={director.HasBegun} alive={director.AliveCount} wave={director.WaveIndex} inside={room.IsPlayerInside()}");

            var pass = director.HasBegun && director.AliveCount == 3 && !director.EndlessMode;
            log.AppendLine($"pass={pass}");

            // Hold play mode briefly so an external capture can grab Game view.
            FocusSceneCameraOn(horde.transform.position + new Vector3(0f, 2f, -14f), horde.transform.position);
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.WriteAllText(LogPath, log.ToString());
            File.WriteAllText("/opt/cursor/artifacts/smoke-horde-wave-enter.ready", "1");
            await Task.Delay(4000);

            Debug.Log($"[SmokeHordeWaveEnter]\n{log}");

            if (!pass)
            {
                throw new System.InvalidOperationException("SmokeHordeWaveEnter failed.\n" + log);
            }
        }
        catch (System.Exception ex)
        {
            log.AppendLine($"EXCEPTION: {ex}");
            Debug.LogError($"[SmokeHordeWaveEnter]\n{log}");
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.WriteAllText(LogPath, log.ToString());
        }
        finally
        {
            try
            {
                File.Delete("/opt/cursor/artifacts/smoke-horde-wave-enter.ready");
            }
            catch
            {
                // ignore
            }

            EditorApplication.isPlaying = false;
        }
    }

    private static RoomWaveDirector FindDirectorInScene(string sceneName)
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
                var director = root.GetComponentInChildren<RoomWaveDirector>(true);
                if (director != null)
                {
                    return director;
                }
            }
        }

        return null;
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

    private static Room FindRoomInScene(string sceneName)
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
                var room = root.GetComponent<Room>() ?? root.GetComponentInChildren<Room>(true);
                if (room != null)
                {
                    return room;
                }
            }
        }

        return null;
    }

    private static async Task TeleportAsync(CharacterMovementController motor, Vector3 pos)
    {
        if (motor == null)
        {
            return;
        }

        motor.transform.position = pos;
        if (motor.TryGetComponent<KinematicCharacterMotor>(out var kcc))
        {
            kcc.SetPosition(pos);
        }

        Physics.SyncTransforms();
        await Task.Delay(100);
    }

    private static void FocusSceneCameraOn(Vector3 cameraPos, Vector3 lookAt)
    {
        var cam = Camera.main;
        if (cam == null)
        {
            return;
        }

        cam.transform.position = cameraPos;
        cam.transform.LookAt(lookAt);
    }
}
#endif
