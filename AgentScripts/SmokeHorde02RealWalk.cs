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
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// REAL walk (MoveX via synthetic CharacterCommandSource) through Horde_01 east then
/// Horde_02 east after waves — compare Gate presence / doors / feet. Not teleport-to-coupler.
/// unity command script run --project-path /agent/repos/actionplatformerroguelite \
///   --file AgentScripts/SmokeHorde02RealWalk.cs --entry SmokeHorde02RealWalk.Run
/// </summary>
public static class SmokeHorde02RealWalk
{
    private const string LogPath = "/opt/cursor/artifacts/smoke-horde02-real-walk.log";
    private const string DebugLogPath = "/opt/cursor/logs/debug.log";
    private const string ShotH1 = "/opt/cursor/artifacts/real-walk-horde01-east.png";
    private const string ShotH2 = "/opt/cursor/artifacts/real-walk-horde02-east.png";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.isPlaying = false;
        }

        EditorSceneManager.OpenScene("Assets/Scenes/Hub.unity", OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
        EditorApplication.delayCall += () => _ = GoAsync();
        return "entered play mode; Horde_02 real-walk probe scheduled";
    }

    private static async Task GoAsync()
    {
        var log = new StringBuilder();
        SmokeMoveDriver driver = null;
        try
        {
            AgentLog("W0", "SmokeHorde02RealWalk:start", "started", "{}");

            for (var i = 0; i < 120 && !EditorApplication.isPlaying; i++)
            {
                await Task.Delay(50);
            }

            await Task.Delay(1000);

            var run = Object.FindAnyObjectByType<RunController>();
            var motor = Object.FindAnyObjectByType<CharacterMovementController>();
            var input = Object.FindAnyObjectByType<PlayerCharacterInput>();
            log.AppendLine($"start motor={(motor != null)} run={(run != null)} input={(input != null)}");

            driver = InstallDriver(motor, input);
            driver.MoveX = 0f;

            // Park then begin so we don't auto-trip hub exit mid-setup.
            await PlaceAsync(motor, new Vector3(0f, 1f, 0f));
            if (run != null && !run.RunActive)
            {
                await run.BeginRunAsync(null);
            }

            await Task.Delay(2000);
            run = Object.FindAnyObjectByType<RunController>();
            log.AppendLine($"afterBegin index={run?.CurrentChainIndex} loaded={DumpLoaded(run)}");

            // --- Segment A: walk Horde_01 east exit (known-good baseline) ---
            await PlaceNearWestOfAsync(motor, run = Object.FindAnyObjectByType<RunController>(), 2, -8f);
            await WaitIndexAsync(run, 2, 50);
            KillNearbyEnemies("Horde_01");
            var h1East = await WalkEastToCouplerAsync(log, motor, driver, roomIndex: 2, label: "Horde_01");
            TryShot(ShotH1);
            DumpEastExit(log, "Horde_01_east", nextGateIndex: 3);

            // --- Segment B: continue walking into Gate@3 → Horde_02, fight, then east ---
            // Keep MoveX=+1; do not teleport onto Gate@5.
            driver.MoveX = 1f;
            var deadline = Time.realtimeSinceStartup + 45f;
            var reachedHorde2 = false;
            while (Time.realtimeSinceStartup < deadline)
            {
                run = Object.FindAnyObjectByType<RunController>();
                KillNearbyEnemies("Horde_01");
                KillNearbyEnemies("Horde_02");

                if (run != null && run.CurrentChainIndex >= 4)
                {
                    reachedHorde2 = true;
                }

                if (run != null
                    && run.RoomLoader != null
                    && run.RoomLoader.TryGet(4, out var h2)
                    && h2 != null
                    && motor != null
                    && motor.transform.position.x > h2.transform.position.x - 5f
                    && run.CurrentChainIndex >= 4)
                {
                    reachedHorde2 = true;
                    break;
                }

                // Safety: if stuck > 8s still west of Gate3, nudge just west of Gate3 throat then resume walk.
                if (Time.realtimeSinceStartup > deadline - 35f
                    && run != null
                    && run.CurrentChainIndex < 3
                    && run.RoomLoader.TryGet(3, out var g3)
                    && g3 != null
                    && motor.transform.position.x < g3.transform.position.x - 15f)
                {
                    log.AppendLine("nudge: place west of Gate@3 then resume walk");
                    await PlaceAsync(motor, g3.transform.position + new Vector3(-6f, 1f, 0f));
                }

                await Task.Delay(100);
            }

            run = Object.FindAnyObjectByType<RunController>();
            log.AppendLine(
                $"arrivedHorde2={reachedHorde2} index={run?.CurrentChainIndex} " +
                $"player={Fmt(motor)} loaded={DumpLoaded(run)} runActive={(run != null && run.RunActive)}");
            AgentLog(
                "W3",
                "SmokeHorde02RealWalk:arrivedHorde2",
                "state",
                "{\"index\":" + (run?.CurrentChainIndex ?? -1)
                + ",\"hasGate5\":" + (run?.RoomLoader != null && run.RoomLoader.TryGet(5, out _)).ToString().ToLower()
                + ",\"runActive\":" + (run != null && run.RunActive).ToString().ToLower() + "}");

            // Stay in Horde_02: clear waves while walking slowly / holding.
            driver.MoveX = 0.15f;
            var director = FindDirector("Horde_02");
            var clearDeadline = Time.realtimeSinceStartup + 25f;
            var clearTicks = 0;
            while (Time.realtimeSinceStartup < clearDeadline && director != null && !director.IsCleared)
            {
                clearTicks++;
                KillNearbyEnemies("Horde_02");
                run = Object.FindAnyObjectByType<RunController>();
                if (clearTicks % 5 == 0)
                {
                    DumpEastExit(log, $"fight{clearTicks}", nextGateIndex: 5);
                }

                await Task.Delay(300);
                director = FindDirector("Horde_02");
            }

            log.AppendLine(
                $"afterFight cleared={director?.IsCleared} ticks={clearTicks} " +
                $"index={run?.CurrentChainIndex} hasGate5={(run?.RoomLoader != null && run.RoomLoader.TryGet(5, out _))}");

            // Real walk to Horde_02 east coupler + past it.
            var h2East = await WalkEastToCouplerAsync(log, motor, driver, roomIndex: 4, label: "Horde_02");
            TryShot(ShotH2);
            DumpEastExit(log, "Horde_02_east", nextGateIndex: 5);

            // One more second of walking past coupler into whatever is (or isn't) ahead.
            driver.MoveX = 1f;
            var pastUntil = Time.realtimeSinceStartup + 2.5f;
            while (Time.realtimeSinceStartup < pastUntil)
            {
                KillNearbyEnemies("Horde_02");
                await Task.Delay(100);
            }

            driver.MoveX = 0f;
            run = Object.FindAnyObjectByType<RunController>();
            DumpEastExit(log, "Horde_02_pastEast", nextGateIndex: 5);
            var feet = RaycastFeet(motor != null ? motor.transform.position : Vector3.zero);
            var hasGate5 = run?.RoomLoader != null && run.RoomLoader.TryGet(5, out var gate5) && gate5 != null;
            var gateDist = hasGate5 ? Vector3.Distance(motor.transform.position, gate5.transform.position) : -1f;

            AgentLog(
                "W5",
                "SmokeHorde02RealWalk:assert",
                "past east",
                "{\"index\":" + (run?.CurrentChainIndex ?? -1)
                + ",\"hasGate5\":" + hasGate5.ToString().ToLower()
                + ",\"gateDist\":" + gateDist.ToString("F2")
                + ",\"feet\":\"" + Esc(feet)
                + "\",\"player\":\"" + Fmt(motor)
                + "\",\"runActive\":" + (run != null && run.RunActive).ToString().ToLower() + "}");

            var pass = hasGate5 && feet.Contains("Gate") && run != null && run.CurrentChainIndex >= 4 && run.RunActive;
            log.AppendLine(
                $"COMPARE h1EastFeet={h1East} h2EastFeet={h2East} pastFeet={feet} " +
                $"hasGate5={hasGate5} gateDist={gateDist:F1} pass={pass}");

            Write(log);
            Debug.Log($"[SmokeHorde02RealWalk]\n{log}");
            if (!pass)
            {
                throw new System.InvalidOperationException("Real-walk Horde_02 east exit failed.\n" + log);
            }
        }
        catch (System.Exception ex)
        {
            log.AppendLine($"EXCEPTION: {ex}");
            Write(log);
            Debug.LogError($"[SmokeHorde02RealWalk]\n{log}");
        }
        finally
        {
            if (driver != null)
            {
                driver.MoveX = 0f;
            }

            EditorApplication.isPlaying = false;
        }
    }

    private static SmokeMoveDriver InstallDriver(CharacterMovementController motor, PlayerCharacterInput input)
    {
        if (motor == null)
        {
            return null;
        }

        if (input != null)
        {
            input.enabled = false;
        }

        var driver = motor.gameObject.GetComponent<SmokeMoveDriver>();
        if (driver == null)
        {
            driver = motor.gameObject.AddComponent<SmokeMoveDriver>();
        }

        var so = new SerializedObject(motor);
        so.FindProperty("input").objectReferenceValue = driver;
        so.ApplyModifiedPropertiesWithoutUndo();
        driver.MoveX = 0f;
        return driver;
    }

    private static async Task<string> WalkEastToCouplerAsync(
        StringBuilder log,
        CharacterMovementController motor,
        SmokeMoveDriver driver,
        int roomIndex,
        string label)
    {
        var run = Object.FindAnyObjectByType<RunController>();
        if (run?.RoomLoader == null || !run.RoomLoader.TryGet(roomIndex, out var room) || room == null || motor == null)
        {
            log.AppendLine($"{label}: missing room {roomIndex}");
            return "MISSING";
        }

        var targetX = room.NextCoupler != null ? room.NextCoupler.Position.x : room.transform.position.x + 30f;
        // Start from west-of-center so we walk the east half for real.
        var start = room.transform.position + new Vector3(-4f, 1f, 0f);
        if (motor.transform.position.x < start.x - 2f || motor.transform.position.x > targetX)
        {
            await PlaceAsync(motor, start);
        }

        driver.MoveX = 1f;
        var deadline = Time.realtimeSinceStartup + 20f;
        string lastFeet = "n/a";
        while (Time.realtimeSinceStartup < deadline)
        {
            KillNearbyEnemies(room.gameObject.scene.name);
            run = Object.FindAnyObjectByType<RunController>();
            lastFeet = RaycastFeet(motor.transform.position);
            if (motor.transform.position.x >= targetX - 0.75f)
            {
                break;
            }

            // If KCC got stuck, brief hop via jump flag.
            if (Time.frameCount % 90 == 0 && Mathf.Abs(motor.GetComponent<KinematicCharacterController.KinematicCharacterMotor>().Velocity.x) < 0.2f)
            {
                driver.JumpDown = true;
            }

            await Task.Delay(50);
        }

        driver.MoveX = 0f;
        log.AppendLine(
            $"{label}: walked to x={motor.transform.position.x:F2} target={targetX:F2} " +
            $"index={run?.CurrentChainIndex} feet={lastFeet}");
        return lastFeet;
    }

    private static void DumpEastExit(StringBuilder log, string tag, int nextGateIndex)
    {
        var run = Object.FindAnyObjectByType<RunController>();
        var motor = Object.FindAnyObjectByType<CharacterMovementController>();
        var hasGate = run?.RoomLoader != null && run.RoomLoader.TryGet(nextGateIndex, out var gateMod) && gateMod != null;
        var gate = hasGate
            ? gateMod.GetComponent<Gate>() ?? gateMod.GetComponentInChildren<Gate>(true)
            : null;

        var doorDump = new StringBuilder();
        if (hasGate)
        {
            foreach (var door in gateMod.GetComponentsInChildren<Door>(true))
            {
                var rend = door.GetComponentInChildren<Renderer>();
                doorDump.Append($"{door.name}:{door.CurrentState}:rend={(rend != null && rend.enabled)};");
            }
        }

        var throatArmed = "n/a";
        if (gate != null)
        {
            var so = new SerializedObject(gate);
            var armed = so.FindProperty("throatArmed");
            throatArmed = armed != null ? armed.boolValue.ToString() : "noProp";
        }

        var feet = RaycastFeet(motor != null ? motor.transform.position : Vector3.zero);
        log.AppendLine(
            $"  [{tag}] index={run?.CurrentChainIndex} hasGate{nextGateIndex}={hasGate} " +
            $"gatePos={(hasGate ? gateMod.transform.position.ToString("F2") : "n/a")} " +
            $"active={(hasGate && gateMod.gameObject.activeInHierarchy)} " +
            $"throatArmed={throatArmed} doors={{{doorDump}}} " +
            $"player={Fmt(motor)} feet={feet} loaded={DumpLoaded(run)} " +
            $"runActive={(run != null && run.RunActive)}");

        AgentLog(
            "W5",
            "SmokeHorde02RealWalk:DumpEastExit",
            tag,
            "{\"index\":" + (run?.CurrentChainIndex ?? -1)
            + ",\"hasGate\":" + hasGate.ToString().ToLower()
            + ",\"gatePos\":\"" + (hasGate ? gateMod.transform.position.ToString("F2") : "n/a")
            + "\",\"feet\":\"" + Esc(feet)
            + "\",\"player\":\"" + Fmt(motor) + "\"}");
    }

    private static async Task PlaceNearWestOfAsync(
        CharacterMovementController motor,
        RunController run,
        int index,
        float localXOffset)
    {
        if (run?.RoomLoader == null)
        {
            return;
        }

        for (var i = 0; i < 40; i++)
        {
            if (run.RoomLoader.TryGet(index, out var mod) && mod != null)
            {
                await PlaceAsync(motor, mod.transform.position + new Vector3(localXOffset, 1f, 0f));
                return;
            }

            await Task.Delay(100);
            run = Object.FindAnyObjectByType<RunController>();
        }
    }

    private static async Task WaitIndexAsync(RunController run, int minIndex, int tries)
    {
        for (var i = 0; i < tries; i++)
        {
            run = Object.FindAnyObjectByType<RunController>();
            if (run != null && run.CurrentChainIndex >= minIndex)
            {
                return;
            }

            await Task.Delay(100);
        }
    }

    private static void KillNearbyEnemies(string sceneName)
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

    private static async Task PlaceAsync(CharacterMovementController motor, Vector3 pos)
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

    private static string DumpLoaded(RunController run)
    {
        if (run?.RoomLoader == null)
        {
            return "";
        }

        var parts = new List<string>();
        for (var i = 0; i < 15; i++)
        {
            if (run.RoomLoader.TryGet(i, out var m) && m != null)
            {
                parts.Add($"{i}:{m.gameObject.scene.name}@{m.transform.position.x:F0}");
            }
        }

        return string.Join(",", parts);
    }

    private static string RaycastFeet(Vector3 pos)
    {
        Physics.SyncTransforms();
        if (!Physics.Raycast(pos + Vector3.up * 0.5f, Vector3.down, out var hit, 5f, ~0, QueryTriggerInteraction.Ignore))
        {
            return "NONE";
        }

        var mat = "nomat";
        var r = hit.collider.GetComponent<Renderer>() ?? hit.collider.GetComponentInParent<Renderer>();
        if (r != null && r.sharedMaterial != null)
        {
            mat = r.sharedMaterial.name;
        }

        return $"{hit.collider.name}@{hit.collider.transform.root.name}#{hit.collider.gameObject.scene.name} mat={mat}";
    }

    private static string Fmt(CharacterMovementController motor) =>
        motor != null ? motor.transform.position.ToString("F2") : "n/a";

    private static string Esc(string s) => s.Replace("\\", "/").Replace("\"", "'");

    private static void TryShot(string path)
    {
        try
        {
            ScreenCapture.CaptureScreenshot(path);
        }
        catch
        {
        }
    }

    private static void AgentLog(string id, string loc, string msg, string data)
    {
        try
        {
            File.AppendAllText(
                DebugLogPath,
                "{\"hypothesisId\":\"" + id + "\",\"location\":\"" + loc
                + "\",\"message\":\"" + msg + "\",\"data\":" + data
                + ",\"timestamp\":" + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n");
        }
        catch
        {
        }
    }

    private static void Write(StringBuilder log)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
        File.WriteAllText(LogPath, log.ToString());
    }

    /// <summary>Synthetic move source for AgentScript smokes (replaces PlayerCharacterInput).</summary>
    public sealed class SmokeMoveDriver : CharacterCommandSource
    {
        public float MoveX;
        public bool JumpDown;

        public override CharacterCommand Consume()
        {
            var cmd = new CharacterCommand
            {
                MoveX = this.MoveX,
                JumpDown = this.JumpDown,
            };
            this.JumpDown = false;
            return cmd;
        }
    }
}
#endif
