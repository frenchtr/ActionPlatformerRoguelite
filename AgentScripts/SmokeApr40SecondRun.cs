#if UNITY_EDITOR
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// APR-40 second-run smoke: walk first lap via teleports, force victory+reanchor,
/// begin second run, thrash early gates, dump coupler gaps / loaded indices.
/// </summary>
public static class SmokeApr40SecondRun
{
    private const string LogPath = "/opt/cursor/artifacts/smoke-apr40-second-run.log";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.isPlaying = false;
        }

        EditorSceneManager.OpenScene("Assets/Scenes/Hub.unity", OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
        EditorApplication.delayCall += () => _ = WaitAndProbeAsync();
        return "entered play mode; APR-40 second-run probe scheduled";
    }

    private static async Task WaitAndProbeAsync()
    {
        var log = new StringBuilder();
        var ok = false;
        try
        {
            for (var i = 0; i < 120 && !EditorApplication.isPlaying; i++)
            {
                await Task.Delay(50);
            }

            await Task.Delay(1500);

            var run = Object.FindAnyObjectByType<RunController>();
            var motor = Object.FindAnyObjectByType<CharacterMovementController>();
            log.AppendLine($"start run={(run != null)} player={(motor != null)}");

            await TeleportAsync(motor, new Vector3(0f, 1f, 0f));
            if (run != null && !run.RunActive)
            {
                await run.BeginRunAsync(null);
            }

            await Task.Delay(1500);
            run = Object.FindAnyObjectByType<RunController>();
            log.AppendLine($"lap1 begin active={run.RunActive} index={run.CurrentChainIndex}");
            DumpLoader(log, run, "lap1-begin");

            // Teleport through every chain step so trailing Hub loads.
            for (var step = 0; step < 20; step++)
            {
                run = Object.FindAnyObjectByType<RunController>();
                if (run == null || run.RoomLoader == null)
                {
                    break;
                }

                var before = run.CurrentChainIndex;
                var next = before + 1;
                if (!run.RoomLoader.TryGet(next, out var module) || module == null)
                {
                    // Force-load ahead if preload lagged.
                    await ForceAdvanceWindowAsync(run);
                    if (!run.RoomLoader.TryGet(next, out module) || module == null)
                    {
                        log.AppendLine($"lap1 stuck before={before} missing next={next}");
                        break;
                    }
                }

                var target = module.PreviousCoupler != null
                    ? module.PreviousCoupler.Position + Vector3.up
                    : module.transform.position + Vector3.up;
                await TeleportAsync(motor, target);
                await TeleportAsync(motor, target + new Vector3(0.5f, 0f, 0f));
                await Task.Delay(900);

                run = Object.FindAnyObjectByType<RunController>();
                log.AppendLine($"lap1 step before={before} after={run.CurrentChainIndex} target={next}");
                if (run.CurrentChainIndex >= 16 || run.CurrentChainIndex == before && before >= 14)
                {
                    break;
                }
            }

            run = Object.FindAnyObjectByType<RunController>();
            DumpLoader(log, run, "pre-reanchor");

            // Force victory + trailing hub arrival / re-anchor.
            ForceBossVictory(run);
            await Task.Delay(500);

            // Ensure trailing hub is current and re-anchor.
            await ForceTrailingHubAndReanchorAsync(run, motor, log);
            await Task.Delay(1500);

            run = Object.FindAnyObjectByType<RunController>();
            log.AppendLine($"post-reanchor active={run.RunActive} index={run.CurrentChainIndex} eastPlug={run.RoomLoader.HasHubEastPlug}");
            DumpLoader(log, run, "post-reanchor");
            LogChainGaps(log, run, "post-reanchor");

            // Start second run through Hub exit Gate.
            if (run.RoomLoader.TryGet(1, out var gate1) && gate1 != null)
            {
                await TeleportAsync(motor, gate1.transform.position + Vector3.up);
                await TeleportAsync(motor, gate1.transform.position + new Vector3(0.5f, 1f, 0f));
                await Task.Delay(1500);
            }

            run = Object.FindAnyObjectByType<RunController>();
            log.AppendLine($"lap2 afterGate active={run.RunActive} index={run.CurrentChainIndex}");
            DumpLoader(log, run, "lap2-afterGate");
            LogChainGaps(log, run, "lap2-afterGate");

            // Thrash several more advances on second lap.
            for (var step = 0; step < 6; step++)
            {
                run = Object.FindAnyObjectByType<RunController>();
                var before = run.CurrentChainIndex;
                var next = before + 1;
                if (!run.RoomLoader.TryGet(next, out var module) || module == null)
                {
                    log.AppendLine($"lap2 VOID RISK before={before} missing next={next}");
                    DumpLoader(log, run, $"lap2-void-{step}");
                    break;
                }

                var target = module.PreviousCoupler != null
                    ? module.PreviousCoupler.Position + Vector3.up
                    : module.transform.position + Vector3.up;
                await TeleportAsync(motor, target);
                await TeleportAsync(motor, target + new Vector3(0.5f, 0f, 0f));
                await Task.Delay(1000);

                run = Object.FindAnyObjectByType<RunController>();
                var gap = MaxChainGap(run);
                log.AppendLine($"lap2 step before={before} after={run.CurrentChainIndex} gap={gap:F3}");
                LogChainGaps(log, run, $"lap2-step{step}");
                if (gap > 2f)
                {
                    log.AppendLine("lap2 LARGE GAP detected");
                    break;
                }
            }

            run = Object.FindAnyObjectByType<RunController>();
            var finalGap = MaxChainGap(run);
            ok = run != null && run.RunActive && run.CurrentChainIndex >= 2 && finalGap <= 2f;
            log.AppendLine($"final index={run.CurrentChainIndex} gap={finalGap:F3} RESULT={(ok ? "PASS" : "FAIL")}");
        }
        catch (System.Exception ex)
        {
            log.AppendLine("EXCEPTION " + ex);
        }
        finally
        {
            System.IO.File.WriteAllText(LogPath, log.ToString());
            Debug.Log("[SmokeApr40SecondRun]\n" + log);
            EditorApplication.isPlaying = false;
        }
    }

    private static async Task ForceAdvanceWindowAsync(RunController run)
    {
        var method = typeof(RunController).GetMethod(
            "EnsurePreloadWindowAsync",
            BindingFlags.Instance | BindingFlags.NonPublic);
        if (method != null)
        {
            var task = method.Invoke(run, null) as Task;
            if (task != null)
            {
                await task;
            }
        }
    }

    private static void ForceBossVictory(RunController run)
    {
        var trackerBehaviour = Object.FindAnyObjectByType<RunEndTrackerBehaviour>();
        var tracker = trackerBehaviour != null ? trackerBehaviour.Tracker : null;
        if (tracker == null)
        {
            return;
        }

        // Mark boss reached so walkout/reanchor paths allow continuation.
        var bossField = typeof(RunController).GetField(
            "bossEncounterReached",
            BindingFlags.Instance | BindingFlags.NonPublic);
        bossField?.SetValue(run, true);

        var complete = typeof(RunEndTracker).GetMethod(
            "CompleteBossVictory",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (complete != null)
        {
            complete.Invoke(tracker, null);
            return;
        }

        // Fallback: publish victory via whatever public API exists.
        var endBoss = typeof(RunEndTracker).GetMethod(
            "NotifyBossCleared",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        endBoss?.Invoke(tracker, null);
    }

    private static async Task ForceTrailingHubAndReanchorAsync(
        RunController run,
        CharacterMovementController motor,
        StringBuilder log)
    {
        var trailing = 16;
        if (run.RoomLoader.TryGet(trailing, out var hub) && hub != null)
        {
            await TeleportAsync(motor, hub.transform.position + Vector3.up);
            await Task.Delay(500);
        }

        var onTrailing = typeof(RunController).GetMethod(
            "OnTrailingHubEnteredAsync",
            BindingFlags.Instance | BindingFlags.NonPublic);
        if (onTrailing != null)
        {
            var task = onTrailing.Invoke(run, null) as Task;
            if (task != null)
            {
                await task;
                log.AppendLine("forced OnTrailingHubEnteredAsync");
                return;
            }
        }

        var reanchor = typeof(RunController).GetMethod(
            "ReanchorChainOnCurrentHubAsync",
            BindingFlags.Instance | BindingFlags.NonPublic);
        if (reanchor != null)
        {
            var indexField = typeof(RunController).GetField(
                "currentChainIndex",
                BindingFlags.Instance | BindingFlags.NonPublic);
            indexField?.SetValue(run, trailing);
            var task = reanchor.Invoke(run, null) as Task;
            if (task != null)
            {
                await task;
                log.AppendLine("forced ReanchorChainOnCurrentHubAsync");
            }
        }
    }

    private static void DumpLoader(StringBuilder log, RunController run, string label)
    {
        if (run?.RoomLoader == null)
        {
            log.AppendLine($"{label} no-loader");
            return;
        }

        var parts = new StringBuilder();
        for (var i = 0; i < 20; i++)
        {
            if (!run.RoomLoader.TryGet(i, out var module) || module == null)
            {
                continue;
            }

            parts.Append($"[{i}:{module.gameObject.scene.name}@{module.transform.position.x:F1}] ");
        }

        log.AppendLine(
            $"{label} index={run.CurrentChainIndex} loaded={run.RoomLoader.LoadedCount} " +
            $"west={run.RoomLoader.HasHubWestPlug} east={run.RoomLoader.HasHubEastPlug} {parts}");
    }

    private static void LogChainGaps(StringBuilder log, RunController run, string label)
    {
        if (run?.RoomLoader == null)
        {
            return;
        }

        LevelModule prev = null;
        var prevIndex = -1;
        for (var i = 0; i < 20; i++)
        {
            if (!run.RoomLoader.TryGet(i, out var module) || module == null)
            {
                continue;
            }

            if (prev != null && prev.NextCoupler != null && module.PreviousCoupler != null)
            {
                var gap = Vector3.Distance(prev.NextCoupler.Position, module.PreviousCoupler.Position);
                log.AppendLine($"{label} gap {prevIndex}->{i}={gap:F3}");
            }

            prev = module;
            prevIndex = i;
        }
    }

    private static float MaxChainGap(RunController run)
    {
        if (run?.RoomLoader == null)
        {
            return float.PositiveInfinity;
        }

        float max = 0f;
        LevelModule prev = null;
        for (var i = 0; i < 20; i++)
        {
            if (!run.RoomLoader.TryGet(i, out var module) || module == null)
            {
                continue;
            }

            if (prev != null && prev.NextCoupler != null && module.PreviousCoupler != null)
            {
                max = Mathf.Max(max, Vector3.Distance(prev.NextCoupler.Position, module.PreviousCoupler.Position));
            }

            prev = module;
        }

        return max;
    }

    private static async Task TeleportAsync(CharacterMovementController motor, Vector3 worldPos)
    {
        if (motor == null)
        {
            return;
        }

        if (!motor)
        {
            return;
        }

        if (motor.TryGetComponent<KinematicCharacterController.KinematicCharacterMotor>(out var kcc))
        {
            kcc.SetPosition(worldPos);
        }
        else
        {
            motor.transform.position = worldPos;
        }

        Physics.SyncTransforms();
        await Task.Delay(80);
    }
}
#endif
