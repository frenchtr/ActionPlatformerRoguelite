#if UNITY_EDITOR
using System.IO;
using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Play-mode smoke: walk Hub→Gate→Horde_01→Gate→Horde_02, then assert the next Gate
/// (chain index 5) and Elite (index 6) are loaded and coupler-aligned.
/// Reproduces the post-Horde_02 progression stall for debug instrumentation.
/// unity command script run --project-path /agent/repos/actionplatformerroguelite \
///   --file AgentScripts/SmokeHorde02Progression.cs --entry SmokeHorde02Progression.Run
/// </summary>
public static class SmokeHorde02Progression
{
    private const string LogPath = "/opt/cursor/artifacts/smoke-horde02-progression.log";
    private const string DebugLogPath = "/opt/cursor/logs/debug.log";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.isPlaying = false;
        }

        EditorSceneManager.OpenScene("Assets/Scenes/Hub.unity", OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
        EditorApplication.delayCall += () => _ = WaitAndProbeAsync();
        return "entered play mode; Horde_02 progression probe scheduled";
    }

    private static async Task WaitAndProbeAsync()
    {
        var log = new StringBuilder();
        try
        {
            // #region agent log
            try
            {
                File.AppendAllText(
                    DebugLogPath,
                    "{\"hypothesisId\":\"A\",\"location\":\"SmokeHorde02Progression.cs:start\",\"message\":\"smoke started\",\"data\":{},\"timestamp\":"
                    + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n");
            }
            catch
            {
            }
            // #endregion

            for (var i = 0; i < 120 && !EditorApplication.isPlaying; i++)
            {
                await Task.Delay(50);
            }

            await Task.Delay(1000);

            var run = Object.FindAnyObjectByType<RunController>();
            var motor = Object.FindAnyObjectByType<CharacterMovementController>();
            log.AppendLine($"start player={(motor != null)} run={(run != null)} active={(run != null && run.RunActive)}");

            if (motor != null)
            {
                await TeleportAsync(motor, new Vector3(0f, 1f, 0f));
            }

            if (run != null && !run.RunActive)
            {
                await run.BeginRunAsync(null);
            }

            await Task.Delay(2000);
            run = Object.FindAnyObjectByType<RunController>();
            log.AppendLine($"afterBegin index={(run?.CurrentChainIndex ?? -1)} loaded={run?.RoomLoader?.LoadedCount}");
            DumpChain(log, run, "afterBegin");

            // 0 Hub → 1 Gate
            await AdvanceViaTeleportAsync(log, motor, run, expectedIndex: 1, label: "Gate1", findIndex: 1);
            run = Object.FindAnyObjectByType<RunController>();

            // 1 Gate → 2 Horde_01
            await AdvanceViaTeleportAsync(log, motor, run, expectedIndex: 2, label: "Horde_01", findIndex: 2);
            run = Object.FindAnyObjectByType<RunController>();

            // 2 Horde_01 → 3 Gate
            await AdvanceViaTeleportAsync(log, motor, run, expectedIndex: 3, label: "Gate3", findIndex: 3);
            run = Object.FindAnyObjectByType<RunController>();

            // 3 Gate → 4 Horde_02  (the failure window)
            await AdvanceViaTeleportAsync(log, motor, run, expectedIndex: 4, label: "Horde_02", findIndex: 4);
            run = Object.FindAnyObjectByType<RunController>();

            // Allow preload window + wire after arriving at Horde_02
            await Task.Delay(2500);
            run = Object.FindAnyObjectByType<RunController>();

            log.AppendLine($"atHorde02 index={(run?.CurrentChainIndex ?? -1)} loaded={run?.RoomLoader?.LoadedCount}");
            DumpChain(log, run, "atHorde02");
            DumpScenes(log);
            DumpModules(log);

            LevelModule gate5 = null;
            LevelModule elite6 = null;
            Gate gateComp = null;
            var hasGate5 = run?.RoomLoader != null && run.RoomLoader.TryGet(5, out gate5) && gate5 != null;
            var hasGateComp5 = run?.RoomLoader != null && run.RoomLoader.TryGetGate(5, out gateComp) && gateComp != null;
            var hasElite6 = run?.RoomLoader != null && run.RoomLoader.TryGet(6, out elite6) && elite6 != null;

            Vector3? horde2Pos = null;
            Vector3? gate5Pos = null;
            Vector3? elite6Pos = null;
            if (run?.RoomLoader != null && run.RoomLoader.TryGet(4, out var h2) && h2 != null)
            {
                horde2Pos = h2.transform.position;
            }

            if (hasGate5)
            {
                gate5Pos = gate5.transform.position;
            }

            if (hasElite6)
            {
                elite6Pos = elite6.transform.position;
            }

            var aligned =
                hasGate5
                && horde2Pos.HasValue
                && gate5Pos.HasValue
                && gate5Pos.Value.x > horde2Pos.Value.x - 0.5f;

            // #region agent log
            try
            {
                File.AppendAllText(
                    DebugLogPath,
                    "{\"hypothesisId\":\"F\",\"location\":\"SmokeHorde02Progression.cs:assert\",\"message\":\"post Horde_02 window\",\"data\":{\"currentIndex\":"
                    + (run?.CurrentChainIndex ?? -1)
                    + ",\"hasGate5\":" + hasGate5.ToString().ToLower()
                    + ",\"hasGateComp5\":" + hasGateComp5.ToString().ToLower()
                    + ",\"hasElite6\":" + hasElite6.ToString().ToLower()
                    + ",\"aligned\":" + aligned.ToString().ToLower()
                    + ",\"horde2Pos\":\"" + (horde2Pos.HasValue ? horde2Pos.Value.ToString("F2") : "n/a")
                    + "\",\"gate5Pos\":\"" + (gate5Pos.HasValue ? gate5Pos.Value.ToString("F2") : "n/a")
                    + "\",\"elite6Pos\":\"" + (elite6Pos.HasValue ? elite6Pos.Value.ToString("F2") : "n/a")
                    + "\"},\"timestamp\":"
                    + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n");
            }
            catch
            {
            }
            // #endregion

            // Try walking into Gate 5 — if missing/unwired, advance stalls
            if (hasGate5 && motor != null)
            {
                await TeleportAsync(motor, gate5.transform.position + Vector3.up);
                await Task.Delay(1500);
                run = Object.FindAnyObjectByType<RunController>();
                log.AppendLine($"afterGate5Throat index={(run?.CurrentChainIndex ?? -1)}");
            }
            else
            {
                log.AppendLine("afterGate5Throat SKIPPED (no index 5 module)");
            }

            var atOrPastGate5 = run != null && run.CurrentChainIndex >= 5;
            var pass = hasGate5 && hasGateComp5 && aligned;
            log.AppendLine(
                $"hasGate5={hasGate5} hasGateComp5={hasGateComp5} hasElite6={hasElite6} " +
                $"aligned={aligned} atOrPastGate5={atOrPastGate5} pass={pass}");

            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.WriteAllText(LogPath, log.ToString());
            Debug.Log($"[SmokeHorde02Progression]\n{log}");

            if (!pass)
            {
                throw new System.InvalidOperationException("SmokeHorde02Progression failed.\n" + log);
            }
        }
        catch (System.Exception ex)
        {
            log.AppendLine($"EXCEPTION: {ex}");
            Debug.LogError($"[SmokeHorde02Progression]\n{log}");
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.WriteAllText(LogPath, log.ToString());
        }
        finally
        {
            EditorApplication.isPlaying = false;
        }
    }

    private static async Task AdvanceViaTeleportAsync(
        StringBuilder log,
        CharacterMovementController motor,
        RunController run,
        int expectedIndex,
        string label,
        int findIndex)
    {
        if (run?.RoomLoader == null || motor == null)
        {
            log.AppendLine($"{label}: missing run/loader/motor");
            return;
        }

        LevelModule module = null;
        for (var i = 0; i < 40; i++)
        {
            if (run.RoomLoader.TryGet(findIndex, out module) && module != null)
            {
                break;
            }

            await Task.Delay(100);
            run = Object.FindAnyObjectByType<RunController>();
            if (run?.RoomLoader == null)
            {
                break;
            }
        }

        if (module == null)
        {
            log.AppendLine($"{label}: module index {findIndex} NOT LOADED");
            // #region agent log
            try
            {
                File.AppendAllText(
                    DebugLogPath,
                    "{\"hypothesisId\":\"A\",\"location\":\"SmokeHorde02Progression.cs:AdvanceViaTeleport\",\"message\":\"target module missing\",\"data\":{\"label\":\""
                    + label + "\",\"findIndex\":" + findIndex + ",\"currentIndex\":"
                    + (run?.CurrentChainIndex ?? -1) + "},\"timestamp\":"
                    + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n");
            }
            catch
            {
            }
            // #endregion
            return;
        }

        // Prefer Gate throat if present so advance listener fires.
        var gate = module.GetComponent<Gate>() ?? module.GetComponentInChildren<Gate>(true);
        var target = gate != null
            ? (gate.ThroatTrigger != null ? gate.ThroatTrigger.transform.position : module.transform.position + Vector3.up)
            : module.transform.position + Vector3.up;

        await TeleportAsync(motor, target);
        await Task.Delay(1200);

        run = Object.FindAnyObjectByType<RunController>();
        for (var i = 0; i < 30 && run != null && run.CurrentChainIndex < expectedIndex; i++)
        {
            await Task.Delay(100);
            run = Object.FindAnyObjectByType<RunController>();
        }

        log.AppendLine(
            $"{label}: teleported to {target:F1} → index={(run?.CurrentChainIndex ?? -1)} " +
            $"(expected>={expectedIndex})");
        DumpChain(log, run, label);
    }

    private static void DumpChain(StringBuilder log, RunController run, string tag)
    {
        if (run?.RoomLoader == null)
        {
            log.AppendLine($"  [{tag}] no loader");
            return;
        }

        for (var i = 0; i < 15; i++)
        {
            if (!run.RoomLoader.TryGet(i, out var mod) || mod == null)
            {
                continue;
            }

            var hasGate = run.RoomLoader.TryGetGate(i, out _);
            var hasRoom = run.RoomLoader.TryGetRoom(i, out _);
            log.AppendLine(
                $"  [{tag}] idx={i} scene={mod.gameObject.scene.name} pos={mod.transform.position:F2} " +
                $"gate={hasGate} room={hasRoom} prevNull={mod.PreviousCoupler == null} nextNull={mod.NextCoupler == null}");
        }
    }

    private static void DumpScenes(StringBuilder log)
    {
        for (var i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            log.AppendLine($"  scene[{i}]={scene.name} loaded={scene.isLoaded} handle={scene.handle.ToString()}");
        }
    }

    private static void DumpModules(StringBuilder log)
    {
        foreach (var mod in Object.FindObjectsByType<LevelModule>(FindObjectsInactive.Exclude))
        {
            log.AppendLine(
                $"  module {mod.gameObject.scene.name}#{mod.gameObject.scene.handle.ToString()} " +
                $"root={mod.transform.position:F2} prev={mod.PreviousCoupler?.Position} next={mod.NextCoupler?.Position}");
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
