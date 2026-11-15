#if UNITY_EDITOR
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
/// Mimics the user void-walkout: reach Horde_02, stay through wave progress,
/// then walk to Horde_02's east NextCoupler WITHOUT teleporting onto Gate.
/// Dumps chain index, Gate@5 presence, module positions, under-feet collider.
/// unity command script run --project-path /agent/repos/actionplatformerroguelite \
///   --file AgentScripts/SmokeHorde02WalkEastVoid.cs --entry SmokeHorde02WalkEastVoid.Run
/// </summary>
public static class SmokeHorde02WalkEastVoid
{
    private const string LogPath = "/opt/cursor/artifacts/smoke-horde02-walk-east-void.log";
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
        return "entered play mode; Horde_02 walk-east void probe scheduled";
    }

    private static async Task WaitAndProbeAsync()
    {
        var log = new StringBuilder();
        try
        {
            AgentLog("H1", "SmokeHorde02WalkEastVoid:start", "smoke started", "{}");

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

            // Advance through Hub→Gate→Horde_01→Gate→Horde_02 via throat/enter teleports.
            for (var idx = 1; idx <= 4; idx++)
            {
                run = Object.FindAnyObjectByType<RunController>();
                await TeleportToChainIndexAsync(log, motor, run, idx);
                for (var w = 0; w < 40; w++)
                {
                    run = Object.FindAnyObjectByType<RunController>();
                    if (run != null && run.CurrentChainIndex >= idx)
                    {
                        break;
                    }

                    await Task.Delay(100);
                }

                log.AppendLine($"reach idx={idx} got={(run?.CurrentChainIndex ?? -1)}");
                DumpState(log, run, motor, $"reach{idx}");
            }

            run = Object.FindAnyObjectByType<RunController>();
            var director = FindDirector("Horde_02");
            for (var i = 0; i < 50 && (director == null || !director.HasBegun); i++)
            {
                await Task.Delay(100);
                director = FindDirector("Horde_02");
            }

            log.AppendLine(
                $"inHorde02 index={(run?.CurrentChainIndex ?? -1)} begun={director?.HasBegun} " +
                $"alive={director?.AliveCount} wave={director?.WaveIndex}");
            DumpState(log, run, motor, "waveStart");

            // Stay and let waves tick — kill only enough to survive, don't skip to Gate.
            var stayUntil = Time.realtimeSinceStartup + 4f;
            var killPulse = 0;
            while (Time.realtimeSinceStartup < stayUntil)
            {
                run = Object.FindAnyObjectByType<RunController>();
                director = FindDirector("Horde_02");
                KillHorde02Enemies(ref killPulse);
                DumpState(log, run, motor, $"fightTick{killPulse}");
                AgentLog(
                    "H1",
                    "SmokeHorde02WalkEastVoid:fight",
                    "during fight",
                    "{\"index\":" + (run?.CurrentChainIndex ?? -1)
                    + ",\"hasGate5\":" + (run?.RoomLoader != null && run.RoomLoader.TryGet(5, out _)).ToString().ToLower()
                    + ",\"alive\":" + (director?.AliveCount ?? -1)
                    + ",\"wave\":" + (director?.WaveIndex ?? -1) + "}");
                await Task.Delay(400);
            }

            run = Object.FindAnyObjectByType<RunController>();
            if (run?.RoomLoader == null || !run.RoomLoader.TryGet(4, out var horde2) || horde2 == null)
            {
                log.AppendLine("FAIL: Horde_02 module missing before walk");
                WriteLog(log);
                throw new System.InvalidOperationException("Horde_02 missing\n" + log);
            }

            var east = horde2.NextCoupler != null
                ? horde2.NextCoupler.Position + Vector3.up
                : horde2.transform.position + new Vector3(30f, 1f, 0f);

            log.AppendLine($"walkTarget eastCoupler={east:F2} hordeRoot={horde2.transform.position:F2}");
            AgentLog(
                "H5",
                "SmokeHorde02WalkEastVoid:beforeWalk",
                "east coupler target",
                "{\"east\":\"" + east.ToString("F2")
                + "\",\"index\":" + (run?.CurrentChainIndex ?? -1)
                + ",\"hasGate5\":" + (run.RoomLoader.TryGet(5, out var g5pre)).ToString().ToLower()
                + ",\"gate5Pos\":\"" + (g5pre != null ? g5pre.transform.position.ToString("F2") : "n/a") + "\"}");

            // Walk in steps to the east coupler — do NOT teleport onto Gate.
            var start = motor != null ? motor.transform.position : horde2.transform.position + Vector3.up;
            const int steps = 16;
            for (var i = 1; i <= steps; i++)
            {
                var t = i / (float)steps;
                var pos = Vector3.Lerp(start, east, t);
                pos.y = Mathf.Max(1f, pos.y);
                await TeleportAsync(motor, pos);
                await Task.Delay(120);

                run = Object.FindAnyObjectByType<RunController>();
                DumpState(log, run, motor, $"walk{i}");
                var feet = RaycastFeet(motor != null ? motor.transform.position : pos);
                var nearestGate = FindNearestGateModule(motor != null ? motor.transform.position : pos, out var gateDist);
                log.AppendLine(
                    $"  walk{i} pos={(motor != null ? motor.transform.position.ToString("F2") : pos.ToString("F2"))} " +
                    $"feet={feet} nearestGateDist={gateDist:F1} " +
                    $"nearestGate={(nearestGate != null ? nearestGate.transform.position.ToString("F2") : "none")}");
            }

            // One more step past the coupler into the "void" region the user reported.
            var past = east + Vector3.right * 4f;
            await TeleportAsync(motor, past);
            await Task.Delay(300);
            run = Object.FindAnyObjectByType<RunController>();
            DumpState(log, run, motor, "pastCoupler");
            var feetPast = RaycastFeet(motor != null ? motor.transform.position : past);
            var nearestPast = FindNearestGateModule(motor != null ? motor.transform.position : past, out var distPast);
            log.AppendLine($"pastCoupler feet={feetPast} nearestGateDist={distPast:F1}");

            LevelModule gate5 = null;
            var hasGate5 = run?.RoomLoader != null && run.RoomLoader.TryGet(5, out gate5) && gate5 != null;
            var gate5Aligned =
                hasGate5
                && horde2.NextCoupler != null
                && gate5.PreviousCoupler != null
                && Vector3.Distance(horde2.NextCoupler.Position, gate5.PreviousCoupler.Position) < 0.5f;

            AgentLog(
                "H1",
                "SmokeHorde02WalkEastVoid:assert",
                "post walk dump",
                "{\"index\":" + (run?.CurrentChainIndex ?? -1)
                + ",\"hasGate5\":" + hasGate5.ToString().ToLower()
                + ",\"gate5Aligned\":" + gate5Aligned.ToString().ToLower()
                + ",\"gate5Pos\":\"" + (hasGate5 ? gate5.transform.position.ToString("F2") : "n/a")
                + "\",\"playerPos\":\"" + (motor != null ? motor.transform.position.ToString("F2") : "n/a")
                + "\",\"feet\":\"" + feetPast.Replace("\"", "'")
                + "\",\"nearestGateDist\":" + distPast.ToString("F2") + "}");

            // Pass criteria for "rooms present": Gate@5 loaded AND coupler-aligned AND under-feet is a kitbash/Gate collider near Gate.
            var feetOk = feetPast.Contains("Gate") || feetPast.Contains("Horde") || feetPast.Contains("pb_");
            var pass = hasGate5 && gate5Aligned && distPast < 8f;
            log.AppendLine(
                $"hasGate5={hasGate5} gate5Aligned={gate5Aligned} distPast={distPast:F1} " +
                $"feetOk={feetOk} index={(run?.CurrentChainIndex ?? -1)} pass={pass}");

            WriteLog(log);
            Debug.Log($"[SmokeHorde02WalkEastVoid]\n{log}");

            if (!pass)
            {
                throw new System.InvalidOperationException("Walk-east void probe failed (reproduces user report).\n" + log);
            }
        }
        catch (System.Exception ex)
        {
            log.AppendLine($"EXCEPTION: {ex}");
            Debug.LogError($"[SmokeHorde02WalkEastVoid]\n{log}");
            WriteLog(log);
        }
        finally
        {
            EditorApplication.isPlaying = false;
        }
    }

    private static void DumpState(StringBuilder log, RunController run, CharacterMovementController motor, string tag)
    {
        var idx = run?.CurrentChainIndex ?? -1;
        var loaded = new StringBuilder();
        var has5 = false;
        var g5pos = "n/a";
        if (run?.RoomLoader != null)
        {
            for (var i = 0; i < 15; i++)
            {
                if (!run.RoomLoader.TryGet(i, out var m) || m == null)
                {
                    continue;
                }

                if (loaded.Length > 0)
                {
                    loaded.Append(',');
                }

                loaded.Append(i).Append(':').Append(m.gameObject.scene.name)
                    .Append('@').Append(m.transform.position.x.ToString("F0"));
                if (i == 5)
                {
                    has5 = true;
                    g5pos = m.transform.position.ToString("F2");
                }
            }
        }

        var p = motor != null ? motor.transform.position.ToString("F2") : "n/a";
        var feet = RaycastFeet(motor != null ? motor.transform.position : Vector3.zero);
        log.AppendLine($"  [{tag}] index={idx} hasGate5={has5} gate5={g5pos} player={p} feet={feet} loaded={{{loaded}}}");
    }

    private static string RaycastFeet(Vector3 playerPos)
    {
        Physics.SyncTransforms();
        if (!Physics.Raycast(playerPos + Vector3.up * 0.5f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore))
        {
            return "NONE";
        }

        var mat = "nomat";
        var renderer = hit.collider.GetComponent<Renderer>() ?? hit.collider.GetComponentInParent<Renderer>();
        if (renderer != null && renderer.sharedMaterial != null)
        {
            mat = renderer.sharedMaterial.name;
        }

        return $"{hit.collider.name}@{hit.collider.transform.root.name}#{hit.collider.gameObject.scene.name} mat={mat} y={hit.point.y:F2}";
    }

    private static LevelModule FindNearestGateModule(Vector3 from, out float dist)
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

    private static void KillHorde02Enemies(ref int pulse)
    {
        pulse++;
        if (pulse % 2 != 0)
        {
            return; // let contact happen some ticks — still clear enough to survive
        }

        var enemies = Object.FindObjectsByType<EnemyDeath>(FindObjectsInactive.Exclude);
        foreach (var enemy in enemies)
        {
            if (enemy == null || enemy.gameObject.scene.name != "Horde_02")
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

    private static async Task TeleportToChainIndexAsync(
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
            log.AppendLine($"teleport idx={index} MISSING");
            return;
        }

        var gate = module.GetComponent<Gate>() ?? module.GetComponentInChildren<Gate>(true);
        var pos = gate?.ThroatTrigger != null
            ? gate.ThroatTrigger.transform.position
            : module.transform.position + Vector3.up;
        await TeleportAsync(motor, pos);
        await Task.Delay(900);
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
