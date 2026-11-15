#if UNITY_EDITOR
using System.IO;
using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Fight-path smoke: reach Horde_02, stay through wave-1 spawn + kills, probe exit
/// blockage, walk/teleport to Gate@5 then Elite, assert Elite encounter begins.
/// unity command script run --project-path /agent/repos/actionplatformerroguelite \
///   --file AgentScripts/SmokeHorde02FightProgression.cs --entry SmokeHorde02FightProgression.Run
/// </summary>
public static class SmokeHorde02FightProgression
{
    private const string LogPath = "/opt/cursor/artifacts/smoke-horde02-fight-progression.log";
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
        return "entered play mode; Horde_02 fight progression probe scheduled";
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
                    "{\"hypothesisId\":\"K\",\"location\":\"SmokeHorde02FightProgression.cs:start\",\"message\":\"fight smoke started\",\"data\":{},\"timestamp\":"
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

            // Fast-travel to Horde_02 (index 4) via chain teleports — fight test starts there.
            for (var idx = 1; idx <= 4; idx++)
            {
                run = Object.FindAnyObjectByType<RunController>();
                await TeleportToChainIndexAsync(log, motor, run, idx);
                run = Object.FindAnyObjectByType<RunController>();
                for (var w = 0; w < 40 && run != null && run.CurrentChainIndex < idx; w++)
                {
                    await Task.Delay(100);
                    run = Object.FindAnyObjectByType<RunController>();
                }

                log.AppendLine($"reached idx want={idx} got={(run?.CurrentChainIndex ?? -1)}");
            }

            await Task.Delay(500);
            run = Object.FindAnyObjectByType<RunController>();
            log.AppendLine($"atHorde02 index={(run?.CurrentChainIndex ?? -1)} runActive={(run != null && run.RunActive)}");
            LogPlayerHealth(log, "enterHorde02");

            var director = FindDirectorInScene("Horde_02");
            for (var i = 0; i < 50 && (director == null || !director.HasBegun); i++)
            {
                await Task.Delay(100);
                director = FindDirectorInScene("Horde_02");
            }

            log.AppendLine(
                $"director begun={(director != null && director.HasBegun)} " +
                $"alive={director?.AliveCount} wave={director?.WaveIndex}");

            // Stay in room until wave 1 has spawned enemies.
            for (var i = 0; i < 80 && director != null && director.AliveCount < 1; i++)
            {
                await Task.Delay(100);
                LogPlayerHealth(log, $"waitSpawn{i}");
                if (IsPlayerDead())
                {
                    break;
                }
            }

            director = FindDirectorInScene("Horde_02");
            log.AppendLine(
                $"afterWaitSpawn begun={director?.HasBegun} alive={director?.AliveCount} " +
                $"wave={director?.WaveIndex} playerDead={IsPlayerDead()}");
            DumpDoors(log, "duringWave1");
            ProbeEastExit(log, run);
            SnapshotChain(log, run, "duringWave1");

            // #region agent log
            try
            {
                var cam = Camera.main;
                File.AppendAllText(
                    DebugLogPath,
                    "{\"hypothesisId\":\"G\",\"location\":\"SmokeHorde02FightProgression.cs:duringWave1\",\"message\":\"wave1 snapshot\",\"data\":{\"alive\":"
                    + (director?.AliveCount ?? -1)
                    + ",\"wave\":" + (director?.WaveIndex ?? -1)
                    + ",\"playerDead\":" + IsPlayerDead().ToString().ToLower()
                    + ",\"index\":" + (run?.CurrentChainIndex ?? -1)
                    + ",\"hasGate5\":" + (run?.RoomLoader != null && run.RoomLoader.TryGet(5, out _)).ToString().ToLower()
                    + ",\"camPos\":\"" + (cam != null ? cam.transform.position.ToString("F2") : "n/a")
                    + "\"},\"timestamp\":"
                    + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n");
            }
            catch
            {
            }
            // #endregion

            if (IsPlayerDead() || (run != null && !run.RunActive))
            {
                log.AppendLine("FAIL early: player died / run ended during wave 1 wait");
                WriteLog(log);
                throw new System.InvalidOperationException("Player died during Horde_02 wave 1.\n" + log);
            }

            // Kill wave-1 (and any currently alive) enemies while staying in Horde_02.
            var killRounds = 0;
            while (director != null && director.AliveCount > 0 && killRounds < 20)
            {
                killRounds++;
                KillAliveEnemies(log, killRounds);
                await Task.Delay(400);
                director = FindDirectorInScene("Horde_02");
                LogPlayerHealth(log, $"afterKillRound{killRounds}");
                if (IsPlayerDead())
                {
                    break;
                }
            }

            log.AppendLine(
                $"afterKills alive={director?.AliveCount} wave={director?.WaveIndex} " +
                $"cleared={director?.IsCleared} killRounds={killRounds} playerDead={IsPlayerDead()}");
            DumpDoors(log, "afterKills");
            ProbeEastExit(log, run);

            if (IsPlayerDead())
            {
                log.AppendLine("FAIL: player died while clearing wave 1");
                WriteLog(log);
                throw new System.InvalidOperationException("Player died while clearing Horde_02.\n" + log);
            }

            // Step east toward Gate@5 (tests occlusion / eject / door) rather than instant skip.
            run = Object.FindAnyObjectByType<RunController>();
            if (run?.RoomLoader == null || !run.RoomLoader.TryGet(5, out var gate5) || gate5 == null)
            {
                log.AppendLine("FAIL: Gate@5 missing after wave fight");
                SnapshotChain(log, run, "missingGate5");
                WriteLog(log);
                throw new System.InvalidOperationException("Gate@5 missing after Horde_02 fight.\n" + log);
            }

            var walkOk = await WalkEastTowardAsync(log, motor, gate5.transform.position + Vector3.up, steps: 12);
            log.AppendLine($"walkTowardGate5 ok={walkOk} playerPos={(motor != null ? motor.transform.position.ToString("F2") : "n/a")}");
            LogPlayerHealth(log, "afterWalkGate5");

            // Ensure throat advance
            var gateComp = gate5.GetComponent<Gate>() ?? gate5.GetComponentInChildren<Gate>(true);
            var throatPos = gateComp?.ThroatTrigger != null
                ? gateComp.ThroatTrigger.transform.position
                : gate5.transform.position + Vector3.up;
            await TeleportAsync(motor, throatPos);
            await Task.Delay(1500);

            run = Object.FindAnyObjectByType<RunController>();
            log.AppendLine($"afterGate5 index={(run?.CurrentChainIndex ?? -1)}");
            SnapshotChain(log, run, "afterGate5");

            // Enter Elite and assert encounter begins (hypothesis J).
            if (run?.RoomLoader != null && run.RoomLoader.TryGet(6, out var elite) && elite != null)
            {
                await TeleportAsync(motor, elite.transform.position + Vector3.up);
                await Task.Delay(1500);
            }

            run = Object.FindAnyObjectByType<RunController>();
            var eliteDirector = Object.FindAnyObjectByType<EliteEncounterDirector>();
            for (var i = 0; i < 40 && (eliteDirector == null || !eliteDirector.HasBegun); i++)
            {
                await Task.Delay(100);
                eliteDirector = Object.FindAnyObjectByType<EliteEncounterDirector>();
            }

            log.AppendLine(
                $"atElite index={(run?.CurrentChainIndex ?? -1)} eliteBegun={(eliteDirector != null && eliteDirector.HasBegun)} " +
                $"eliteAlive={eliteDirector?.AliveCount} playerDead={IsPlayerDead()} runActive={(run != null && run.RunActive)}");
            SnapshotChain(log, run, "atElite");
            DumpDoors(log, "atElite");

            // #region agent log
            try
            {
                File.AppendAllText(
                    DebugLogPath,
                    "{\"hypothesisId\":\"J\",\"location\":\"SmokeHorde02FightProgression.cs:assert\",\"message\":\"elite assert\",\"data\":{\"index\":"
                    + (run?.CurrentChainIndex ?? -1)
                    + ",\"eliteBegun\":" + (eliteDirector != null && eliteDirector.HasBegun).ToString().ToLower()
                    + ",\"eliteAlive\":" + (eliteDirector?.AliveCount ?? -1)
                    + ",\"playerDead\":" + IsPlayerDead().ToString().ToLower()
                    + ",\"runActive\":" + (run != null && run.RunActive).ToString().ToLower()
                    + "},\"timestamp\":"
                    + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n");
            }
            catch
            {
            }
            // #endregion

            var pass = run != null
                       && run.CurrentChainIndex >= 5
                       && run.RoomLoader != null
                       && run.RoomLoader.TryGet(5, out _)
                       && run.RoomLoader.TryGet(6, out _)
                       && eliteDirector != null
                       && eliteDirector.HasBegun
                       && eliteDirector.AliveCount > 0
                       && !IsPlayerDead();

            log.AppendLine($"pass={pass}");
            WriteLog(log);
            Debug.Log($"[SmokeHorde02FightProgression]\n{log}");

            if (!pass)
            {
                throw new System.InvalidOperationException("SmokeHorde02FightProgression failed.\n" + log);
            }
        }
        catch (System.Exception ex)
        {
            log.AppendLine($"EXCEPTION: {ex}");
            Debug.LogError($"[SmokeHorde02FightProgression]\n{log}");
            WriteLog(log);
        }
        finally
        {
            EditorApplication.isPlaying = false;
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

    private static async Task<bool> WalkEastTowardAsync(
        StringBuilder log,
        CharacterMovementController motor,
        Vector3 target,
        int steps)
    {
        if (motor == null)
        {
            return false;
        }

        var start = motor.transform.position;
        for (var i = 1; i <= steps; i++)
        {
            var t = i / (float)steps;
            var pos = Vector3.Lerp(start, target, t);
            pos.y = Mathf.Max(pos.y, 1f);
            await TeleportAsync(motor, pos);

            Physics.SyncTransforms();
            var blocked = Physics.Raycast(pos, Vector3.right, out var hit, 2f, ~0, QueryTriggerInteraction.Ignore);
            log.AppendLine(
                $"  walkStep {i}/{steps} pos={pos:F2} blocked={blocked}" +
                (blocked ? $" by={hit.collider.name}@{hit.collider.transform.root.name}" : string.Empty));

            // #region agent log
            try
            {
                File.AppendAllText(
                    DebugLogPath,
                    "{\"hypothesisId\":\"I\",\"location\":\"SmokeHorde02FightProgression.cs:WalkEast\",\"message\":\"step\",\"data\":{\"step\":"
                    + i + ",\"pos\":\"" + pos.ToString("F2") + "\",\"blocked\":" + blocked.ToString().ToLower()
                    + ",\"blocker\":\"" + (blocked ? hit.collider.name : "") + "\",\"playerY\":" + pos.y.ToString("F2")
                    + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n");
            }
            catch
            {
            }
            // #endregion

            if (IsPlayerDead())
            {
                log.AppendLine("  walk aborted — player dead");
                return false;
            }

            await Task.Delay(150);
        }

        return Vector3.Distance(motor.transform.position, target) < 3f;
    }

    private static void KillAliveEnemies(StringBuilder log, int round)
    {
        var enemies = Object.FindObjectsByType<EnemyDeath>(FindObjectsSortMode.None);
        var killed = 0;
        var inHorde02 = 0;
        var sceneCounts = new StringBuilder();
        var scenesSeen = new System.Collections.Generic.Dictionary<string, int>();
        foreach (var enemy in enemies)
        {
            if (enemy == null)
            {
                continue;
            }

            var sceneName = enemy.gameObject.scene.name;
            scenesSeen.TryGetValue(sceneName, out var n);
            scenesSeen[sceneName] = n + 1;
            if (sceneName != "Horde_02")
            {
                continue;
            }

            inHorde02++;
            var health = enemy.GetComponent<HealthBehaviour>();
            if (health?.Health == null || health.Health.IsDead)
            {
                continue;
            }

            while (!health.Health.IsDead)
            {
                health.Health.TakeDamage(null, 50f, null);
            }

            killed++;
        }

        foreach (var pair in scenesSeen)
        {
            if (sceneCounts.Length > 0)
            {
                sceneCounts.Append(',');
            }

            sceneCounts.Append(pair.Key).Append('=').Append(pair.Value);
        }

        log.AppendLine(
            $"  killRound {round}: killed={killed} inHorde02={inHorde02} " +
            $"enemyObjs={enemies.Length} scenes={{{sceneCounts}}}");
    }

    private static void ProbeEastExit(StringBuilder log, RunController run)
    {
        if (run?.RoomLoader == null || !run.RoomLoader.TryGet(4, out var horde) || horde == null)
        {
            log.AppendLine("  eastProbe: no Horde_02");
            return;
        }

        Physics.SyncTransforms();
        var origin = horde.transform.position + new Vector3(0f, 1.5f, 0f);
        var next = horde.NextCoupler != null ? horde.NextCoupler.Position : origin + Vector3.right * 30f;
        var dir = (next - origin).normalized;
        var dist = Vector3.Distance(origin, next) + 5f;

        if (Physics.Raycast(origin, dir, out var hit, dist, ~0, QueryTriggerInteraction.Ignore))
        {
            log.AppendLine(
                $"  eastProbe BLOCKED by {hit.collider.name}@{hit.collider.transform.root.name} " +
                $"at {hit.point:F2} dist={hit.distance:F1}");
        }
        else
        {
            log.AppendLine($"  eastProbe CLEAR toward next coupler dist={dist:F1}");
        }

        // #region agent log
        try
        {
            File.AppendAllText(
                DebugLogPath,
                "{\"hypothesisId\":\"I\",\"location\":\"SmokeHorde02FightProgression.cs:ProbeEastExit\",\"message\":\"east probe\",\"data\":{\"blocked\":"
                + (hit.collider != null).ToString().ToLower()
                + ",\"blocker\":\"" + (hit.collider != null ? hit.collider.name : "")
                + "\",\"dist\":" + (hit.collider != null ? hit.distance.ToString("F2") : "-1")
                + "},\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n");
        }
        catch
        {
        }
        // #endregion
    }

    private static void SnapshotChain(StringBuilder log, RunController run, string tag)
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

            log.AppendLine($"  [{tag}] idx={i} scene={mod.gameObject.scene.name} pos={mod.transform.position:F2}");
        }
    }

    private static void DumpDoors(StringBuilder log, string tag)
    {
        foreach (var door in Object.FindObjectsByType<Door>(FindObjectsInactive.Exclude))
        {
            if (door == null)
            {
                continue;
            }

            var scene = door.gameObject.scene.name;
            if (scene != "Horde_02" && scene != "Gate" && scene != "Elite")
            {
                continue;
            }

            log.AppendLine($"  [{tag}] door {scene}/{door.name} state={door.CurrentState}");
        }
    }

    private static void LogPlayerHealth(StringBuilder log, string tag)
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        var hb = player != null ? player.GetComponentInChildren<HealthBehaviour>() : null;
        var hp = hb?.Health != null ? hb.Health.Current.Value : -1f;
        var dead = hb?.Health != null && hb.Health.IsDead;
        var pos = player != null ? player.transform.position.ToString("F2") : "n/a";
        log.AppendLine($"  [{tag}] playerPos={pos} hp={hp:F1} dead={dead}");

        // #region agent log
        try
        {
            File.AppendAllText(
                DebugLogPath,
                "{\"hypothesisId\":\"G\",\"location\":\"SmokeHorde02FightProgression.cs:LogPlayerHealth\",\"message\":\""
                + tag + "\",\"data\":{\"hp\":" + hp.ToString("F1") + ",\"dead\":" + dead.ToString().ToLower()
                + ",\"pos\":\"" + pos + "\"},\"timestamp\":"
                + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n");
        }
        catch
        {
        }
        // #endregion
    }

    private static bool IsPlayerDead()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        var hb = player != null ? player.GetComponentInChildren<HealthBehaviour>() : null;
        return hb?.Health != null && hb.Health.IsDead;
    }

    private static RoomWaveDirector FindDirectorInScene(string sceneName)
    {
        var directors = Object.FindObjectsByType<RoomWaveDirector>(FindObjectsInactive.Exclude);
        for (var i = 0; i < directors.Length; i++)
        {
            if (directors[i] != null && directors[i].gameObject.scene.name == sceneName)
            {
                return directors[i];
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

        await Task.Delay(80);
    }

    private static void WriteLog(StringBuilder log)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
        File.WriteAllText(LogPath, log.ToString());
    }
}
#endif
