#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// After full Horde_02 clear, probe east coupler, roof (Y), Z-escape, and forced void.
/// Dumps under-feet collider + material (looking for non-ProBuilderDefault dark grey).
/// Captures game_view PNGs at key probes.
/// unity command script run --project-path /agent/repos/actionplatformerroguelite \
///   --file AgentScripts/SmokeHorde02FullClearEscape.cs --entry SmokeHorde02FullClearEscape.Run
/// </summary>
public static class SmokeHorde02FullClearEscape
{
    private const string LogPath = "/opt/cursor/artifacts/smoke-horde02-full-clear-escape.log";
    private const string DebugLogPath = "/opt/cursor/logs/debug.log";
    private const string ShotDir = "/opt/cursor/artifacts";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.isPlaying = false;
        }

        EditorSceneManager.OpenScene("Assets/Scenes/Hub.unity", OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
        EditorApplication.delayCall += () => _ = WaitAndProbeAsync();
        return "entered play mode; Horde_02 full-clear escape probe scheduled";
    }

    private static async Task WaitAndProbeAsync()
    {
        var log = new StringBuilder();
        try
        {
            AgentLog("H6", "SmokeHorde02FullClearEscape:start", "started", "{}");

            for (var i = 0; i < 120 && !EditorApplication.isPlaying; i++)
            {
                await Task.Delay(50);
            }

            await Task.Delay(1000);

            var run = Object.FindAnyObjectByType<RunController>();
            var motor = Object.FindAnyObjectByType<CharacterMovementController>();
            log.AppendLine($"start player={(motor != null)} run={(run != null)}");

            if (motor != null)
            {
                await TeleportAsync(motor, new Vector3(0f, 1f, 0f));
            }

            if (run != null && !run.RunActive)
            {
                await run.BeginRunAsync(null);
            }

            await Task.Delay(1500);

            for (var idx = 1; idx <= 4; idx++)
            {
                run = Object.FindAnyObjectByType<RunController>();
                await TeleportToIndexAsync(log, motor, run, idx);
                for (var w = 0; w < 40 && (run == null || run.CurrentChainIndex < idx); w++)
                {
                    await Task.Delay(100);
                    run = Object.FindAnyObjectByType<RunController>();
                }

                log.AppendLine($"reach {idx} -> {(run?.CurrentChainIndex ?? -1)}");
            }

            run = Object.FindAnyObjectByType<RunController>();
            if (run?.RoomLoader == null || !run.RoomLoader.TryGet(4, out var horde2) || horde2 == null)
            {
                throw new System.InvalidOperationException("Horde_02 missing");
            }

            DumpRoomSurfaceInventory(log, horde2);
            AgentLog(
                "H6",
                "SmokeHorde02FullClearEscape:inventory",
                "surface inventory done",
                "{\"hordePos\":\"" + horde2.transform.position.ToString("F2") + "\"}");

            // Full clear all Horde_02 waves.
            var director = FindDirector("Horde_02");
            for (var i = 0; i < 40 && (director == null || !director.HasBegun); i++)
            {
                await Task.Delay(100);
                director = FindDirector("Horde_02");
            }

            var safety = 0;
            while (director != null && !director.IsCleared && safety < 60)
            {
                safety++;
                KillAllInScene("Horde_02");
                await Task.Delay(350);
                director = FindDirector("Horde_02");
                log.AppendLine(
                    $"clearTick {safety} alive={director?.AliveCount} wave={director?.WaveIndex} " +
                    $"cleared={director?.IsCleared} index={(Object.FindAnyObjectByType<RunController>()?.CurrentChainIndex ?? -1)}");
            }

            log.AppendLine($"afterFullClear cleared={director?.IsCleared} ticks={safety}");
            DumpProbe(log, motor, run = Object.FindAnyObjectByType<RunController>(), "afterClear");

            var root = horde2.transform.position;
            var next = horde2.NextCoupler != null ? horde2.NextCoupler.Position : root + Vector3.right * 30f;
            var prev = horde2.PreviousCoupler != null ? horde2.PreviousCoupler.Position : root + Vector3.left * 30f;

            // Ceiling height for Room_60x20x22 kitbash is ~20–22 local; probe roof tops.
            var probes = new (string tag, Vector3 pos, string hyp)[]
            {
                ("eastInterior", root + new Vector3(25f, 1f, 0f), "H5"),
                ("eastCoupler", next + Vector3.up, "H2"),
                ("pastEastVoid", next + new Vector3(8f, 1f, 0f), "H2"),
                ("roofCenter", root + new Vector3(0f, 22f, 0f), "H6"),
                ("roofEast", root + new Vector3(28f, 22f, 0f), "H6"),
                ("roofPastEast", next + new Vector3(5f, 22f, 0f), "H6"),
                ("zPosEscape", root + new Vector3(10f, 1f, 8f), "H7"),
                ("zNegEscape", root + new Vector3(10f, 1f, -8f), "H7"),
                ("fallBelow", root + new Vector3(10f, -3f, 0f), "H4"),
                ("westExterior", prev + new Vector3(-5f, 1f, 0f), "H5"),
            };

            foreach (var (tag, pos, hyp) in probes)
            {
                await TeleportAsync(motor, pos);
                // Let KCC settle onto whatever ground exists.
                await Task.Delay(250);
                run = Object.FindAnyObjectByType<RunController>();
                var settled = motor != null ? motor.transform.position : pos;
                var feet = RaycastFeetDetailed(settled);
                var nearestGate = NearestGate(settled, out var gateDist);
                log.AppendLine(
                    $"PROBE {tag} want={pos:F2} settled={settled:F2} feet={feet} " +
                    $"gateDist={gateDist:F1} index={(run?.CurrentChainIndex ?? -1)} " +
                    $"hasGate5={(run?.RoomLoader != null && run.RoomLoader.TryGet(5, out _))}");

                AgentLog(
                    hyp,
                    "SmokeHorde02FullClearEscape:probe",
                    tag,
                    "{\"want\":\"" + pos.ToString("F2")
                    + "\",\"settled\":\"" + settled.ToString("F2")
                    + "\",\"feet\":\"" + Escape(feet)
                    + "\",\"gateDist\":" + gateDist.ToString("F2")
                    + ",\"index\":" + (run?.CurrentChainIndex ?? -1)
                    + ",\"nonProBuilderFeet\":" + (!feet.Contains("ProBuilderDefault") && feet != "NONE").ToString().ToLower()
                    + "}");

                TryCapture($"horde02-{tag}");
            }

            // Forced void: step east from coupler with Gate unloaded if possible — simulate missing Gate.
            run = Object.FindAnyObjectByType<RunController>();
            log.AppendLine("NOTE: Gate@5 remains loaded in normal window; void without Gate needs index<=2.");
            DumpProbe(log, motor, run, "final");

            // Summary: any probe landed on non-ProBuilderDefault?
            var logText = log.ToString();
            var darkHit = false;
            foreach (var line in logText.Split('\n'))
            {
                if (line.StartsWith("PROBE ") && line.Contains("feet=") && !line.Contains("ProBuilderDefault") && !line.Contains("feet=NONE"))
                {
                    darkHit = true;
                    log.AppendLine($"MATCH_NON_KITBASH_FEET: {line}");
                }
            }

            log.AppendLine($"darkOrNonKitbashFeetSeen={darkHit}");
            WriteLog(log);
            Debug.Log($"[SmokeHorde02FullClearEscape]\n{log}");
        }
        catch (System.Exception ex)
        {
            log.AppendLine($"EXCEPTION: {ex}");
            Debug.LogError($"[SmokeHorde02FullClearEscape]\n{log}");
            WriteLog(log);
        }
        finally
        {
            EditorApplication.isPlaying = false;
        }
    }

    private static void DumpRoomSurfaceInventory(StringBuilder log, LevelModule horde2)
    {
        log.AppendLine("=== Horde_02 surface inventory ===");
        var renderers = horde2.GetComponentsInChildren<Renderer>(true);
        var seen = new HashSet<string>();
        foreach (var r in renderers)
        {
            if (r == null)
            {
                continue;
            }

            var mat = r.sharedMaterial != null ? r.sharedMaterial.name : "null";
            var col = r.GetComponent<Collider>() != null || r.GetComponentInParent<Collider>() != null;
            var key = $"{r.gameObject.name}|{mat}|{r.bounds.center:F1}|{r.bounds.size:F1}";
            if (!seen.Add(key))
            {
                continue;
            }

            Color baseColor = default;
            var hasColor = false;
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor"))
            {
                baseColor = r.sharedMaterial.GetColor("_BaseColor");
                hasColor = true;
            }

            log.AppendLine(
                $"  surf {r.gameObject.name} mat={mat} hasCol={col} " +
                $"center={r.bounds.center:F2} size={r.bounds.size:F2} " +
                $"baseColor={(hasColor ? baseColor.ToString() : "n/a")} " +
                $"scene={r.gameObject.scene.name}");
        }

        // Also list ANY Default-Material / Floor / non-ProBuilder in loaded scenes.
        log.AppendLine("=== global non-ProBuilderDefault renderers (loaded) ===");
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            if (r?.sharedMaterial == null)
            {
                continue;
            }

            var n = r.sharedMaterial.name;
            if (n.Contains("ProBuilderDefault"))
            {
                continue;
            }

            log.AppendLine(
                $"  other {r.gameObject.name} mat={n} scene={r.gameObject.scene.name} " +
                $"pos={r.transform.position:F2}");
        }
    }

    private static string RaycastFeetDetailed(Vector3 playerPos)
    {
        Physics.SyncTransforms();
        if (!Physics.Raycast(playerPos + Vector3.up * 0.5f, Vector3.down, out var hit, 40f, ~0, QueryTriggerInteraction.Ignore))
        {
            return "NONE";
        }

        var mat = "nomat";
        Color? color = null;
        var renderer = hit.collider.GetComponent<Renderer>() ?? hit.collider.GetComponentInParent<Renderer>();
        if (renderer != null && renderer.sharedMaterial != null)
        {
            mat = renderer.sharedMaterial.name;
            if (renderer.sharedMaterial.HasProperty("_BaseColor"))
            {
                color = renderer.sharedMaterial.GetColor("_BaseColor");
            }
        }

        return $"{hit.collider.name}@{hit.collider.transform.root.name}#{hit.collider.gameObject.scene.name} " +
               $"mat={mat} color={(color.HasValue ? color.Value.ToString() : "n/a")} " +
               $"hitY={hit.point.y:F2} path={GetPath(hit.collider.transform)}";
    }

    private static string GetPath(Transform t)
    {
        var parts = new List<string>();
        while (t != null)
        {
            parts.Add(t.name);
            t = t.parent;
        }

        parts.Reverse();
        return string.Join("/", parts);
    }

    private static LevelModule NearestGate(Vector3 from, out float dist)
    {
        dist = float.MaxValue;
        LevelModule best = null;
        foreach (var mod in Object.FindObjectsByType<LevelModule>(FindObjectsInactive.Exclude))
        {
            if (mod == null || mod.gameObject.scene.name != "Gate")
            {
                continue;
            }

            var d = Vector3.Distance(from, mod.transform.position);
            if (d < dist)
            {
                dist = d;
                best = mod;
            }
        }

        return best;
    }

    private static void DumpProbe(StringBuilder log, CharacterMovementController motor, RunController run, string tag)
    {
        var p = motor != null ? motor.transform.position : Vector3.zero;
        log.AppendLine(
            $"  [{tag}] index={(run?.CurrentChainIndex ?? -1)} player={p:F2} " +
            $"feet={RaycastFeetDetailed(p)} hasGate5={(run?.RoomLoader != null && run.RoomLoader.TryGet(5, out _))}");
    }

    private static void KillAllInScene(string sceneName)
    {
        foreach (var enemy in Object.FindObjectsByType<EnemyDeath>(FindObjectsInactive.Exclude))
        {
            if (enemy == null || enemy.gameObject.scene.name != sceneName)
            {
                continue;
            }

            var health = enemy.GetComponent<HealthBehaviour>();
            if (health?.Health == null || health.Health.IsDead)
            {
                continue;
            }

            health.Health.TakeDamage(null, 999f, null);
        }
    }

    private static void TryCapture(string name)
    {
        try
        {
            var path = $"{ShotDir}/{name}.png";
            // Pipeline capture may be unavailable in batchmode — best-effort via ScreenCapture.
            ScreenCapture.CaptureScreenshot(path);
            AgentLog("H8", "SmokeHorde02FullClearEscape:capture", name, "{\"path\":\"" + path + "\"}");
        }
        catch
        {
        }
    }

    private static async Task TeleportToIndexAsync(
        StringBuilder log,
        CharacterMovementController motor,
        RunController run,
        int index)
    {
        if (run?.RoomLoader == null || motor == null)
        {
            return;
        }

        LevelModule module = null;
        for (var i = 0; i < 40; i++)
        {
            if (run.RoomLoader.TryGet(index, out module) && module != null)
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
            log.AppendLine($"missing idx {index}");
            return;
        }

        var gate = module.GetComponent<Gate>() ?? module.GetComponentInChildren<Gate>(true);
        var pos = gate?.ThroatTrigger != null
            ? gate.ThroatTrigger.transform.position
            : module.transform.position + Vector3.up;
        await TeleportAsync(motor, pos);
        await Task.Delay(800);
    }

    private static RoomWaveDirector FindDirector(string sceneName)
    {
        foreach (var d in Object.FindObjectsByType<RoomWaveDirector>(FindObjectsInactive.Exclude))
        {
            if (d != null && d.gameObject.scene.name == sceneName)
            {
                return d;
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
        if (motor.TryGetComponent<KinematicCharacterController.KinematicCharacterMotor>(out var kcc))
        {
            kcc.SetPosition(pos);
        }

        await Task.Delay(50);
    }

    private static string Escape(string s) => s.Replace("\\", "/").Replace("\"", "'");

    private static void AgentLog(string hypothesisId, string location, string message, string dataJson)
    {
        try
        {
            File.AppendAllText(
                DebugLogPath,
                "{\"hypothesisId\":\"" + hypothesisId + "\",\"location\":\"" + location
                + "\",\"message\":\"" + message + "\",\"data\":" + dataJson
                + ",\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n");
        }
        catch
        {
        }
    }

    private static void WriteLog(StringBuilder log)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
        File.WriteAllText(LogPath, log.ToString());
    }
}
#endif
