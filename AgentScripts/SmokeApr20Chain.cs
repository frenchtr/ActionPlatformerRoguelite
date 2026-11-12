#if UNITY_EDITOR
using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Play-mode smoke: BeginRun, verify Gate doors snap open + hub aperture clear,
/// walk throat→Gap→next Gate, confirm chain advances past Gap.
/// </summary>
public static class SmokeApr20Chain
{
    private const string LogPath = "/opt/cursor/artifacts/smoke-apr20-chain.log";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.isPlaying = false;
        }

        // HubBootstrap loads Gameplay additively — do not open it twice.
        EditorSceneManager.OpenScene("Assets/Scenes/Hub.unity", OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
        EditorApplication.delayCall += () => _ = WaitAndProbeAsync();
        return "entered play mode; chain probe scheduled";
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
            log.AppendLine($"start player={(motor != null)} run={(run != null)} active={(run != null && run.RunActive)} index={(run?.CurrentChainIndex ?? -1)}");

            // Park player in hub interior before beginning so we don't auto-trip gate/gap.
            await TeleportAsync(motor, new Vector3(0f, 1f, 0f));

            if (run != null && !run.RunActive)
            {
                await run.BeginRunAsync(null);
            }

            await Task.Delay(2000);

            run = Object.FindAnyObjectByType<RunController>();
            log.AppendLine($"afterBegin active={(run != null && run.RunActive)} index={(run?.CurrentChainIndex ?? -1)} loaded={CountLoaded()}");
            DumpScenes(log);
            DumpModules(log);
            DumpDoors(log, "afterBegin");
            ProbeHubDoorAperture(log);

            var doorsOpen = true;
            foreach (var door in Object.FindObjectsByType<Door>(FindObjectsInactive.Exclude))
            {
                var so = new SerializedObject(door);
                var leaf = so.FindProperty("doorTransform")?.objectReferenceValue as Transform;
                if (door.CurrentState != DoorState.Open || leaf == null || leaf.localPosition.y < 4f)
                {
                    doorsOpen = false;
                }
            }

            log.AppendLine($"doorsOpen={doorsOpen}");

            // Walk Gate throat using live module position.
            var gate = FindModuleInScene("Gate");
            if (gate != null)
            {
                await TeleportAsync(motor, gate.transform.position + Vector3.up);
                await Task.Delay(1000);
            }

            run = Object.FindAnyObjectByType<RunController>();
            log.AppendLine($"afterThroat index={(run?.CurrentChainIndex ?? -1)} loaded={CountLoaded()}");

            var gap = FindModuleInScene("Gap");
            if (gap != null)
            {
                await TeleportAsync(motor, gap.transform.position + Vector3.up);
                await Task.Delay(1500);
            }

            run = Object.FindAnyObjectByType<RunController>();
            log.AppendLine($"afterGap index={(run?.CurrentChainIndex ?? -1)} loaded={CountLoaded()}");
            DumpScenes(log);
            DumpModules(log);

            var gateCount = 0;
            var hasHorde = false;
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded)
                {
                    continue;
                }

                if (scene.name == "Gate")
                {
                    gateCount++;
                }

                if (scene.name.StartsWith("Horde"))
                {
                    hasHorde = true;
                }
            }

            var advancedPastGap = run != null && run.CurrentChainIndex >= 2;
            var pass = doorsOpen && advancedPastGap && (gateCount >= 2 || hasHorde);
            log.AppendLine($"gateScenes={gateCount} hasHorde={hasHorde} advancedPastGap={advancedPastGap} pass={pass}");

            System.IO.File.WriteAllText(LogPath, log.ToString());
            Debug.Log($"[SmokeApr20Chain]\n{log}");
        }
        catch (System.Exception ex)
        {
            System.IO.File.WriteAllText(LogPath, ex.ToString());
            Debug.LogException(ex);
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

    private static int CountLoaded()
    {
        var n = 0;
        for (var i = 0; i < SceneManager.sceneCount; i++)
        {
            if (SceneManager.GetSceneAt(i).isLoaded)
            {
                n++;
            }
        }

        return n;
    }

    private static void DumpScenes(StringBuilder log)
    {
        for (var i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            log.AppendLine($"  scene[{i}]={scene.name} loaded={scene.isLoaded}");
        }
    }

    private static void DumpModules(StringBuilder log)
    {
        foreach (var mod in Object.FindObjectsByType<LevelModule>(FindObjectsInactive.Exclude))
        {
            log.AppendLine(
                $"  module {mod.gameObject.scene.name} root={mod.transform.position} prev={mod.PreviousCoupler?.Position} next={mod.NextCoupler?.Position}");
        }
    }

    private static void DumpDoors(StringBuilder log, string tag)
    {
        foreach (var door in Object.FindObjectsByType<Door>(FindObjectsInactive.Exclude))
        {
            var so = new SerializedObject(door);
            var leaf = so.FindProperty("doorTransform")?.objectReferenceValue as Transform;
            log.AppendLine(
                $"  [{tag}] {door.gameObject.scene.name}/{door.name} state={door.CurrentState} leafY={(leaf != null ? leaf.localPosition.y.ToString("0.00") : "null")}");
        }
    }

    private static void ProbeHubDoorAperture(StringBuilder log)
    {
        Physics.SyncTransforms();
        var origin = new Vector3(8f, 1.5f, 0f);
        if (Physics.Raycast(origin, Vector3.right, out var hit, 8f, ~0, QueryTriggerInteraction.Ignore))
        {
            log.AppendLine($"  hubDoorRay BLOCKED by {hit.collider.name}@{hit.collider.transform.root.name} at {hit.point}");
        }
        else
        {
            log.AppendLine("  hubDoorRay CLEAR");
        }
    }

    private static async Task TeleportAsync(CharacterMovementController motor, Vector3 pos)
    {
        if (motor == null)
        {
            return;
        }

        motor.transform.position = pos;
        if (motor.TryGetComponent<KinematicCharacterController.KinematicCharacterMotor>(out var kcc))
        {
            kcc.SetPosition(pos);
        }

        await Task.Delay(100);
    }
}
#endif
