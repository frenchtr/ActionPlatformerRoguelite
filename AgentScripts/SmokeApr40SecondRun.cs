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

/// <summary>
/// APR-40 second-run smoke: advance early chain via player teleports, force victory +
/// trailing-Hub load/re-anchor, begin second run, thrash early gates, dump coupler gaps.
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
        try
        {
            for (var i = 0; i < 120 && !EditorApplication.isPlaying; i++)
            {
                await Task.Delay(50);
            }

            await Task.Delay(1500);

            var run = Object.FindAnyObjectByType<RunController>();
            var player = Object.FindAnyObjectByType<PlayerCharacterInput>();
            log.AppendLine($"start run={(run != null)} player={(player != null)}");

            await TeleportAsync(player, new Vector3(0f, 1f, 0f));
            if (run != null && !run.RunActive)
            {
                await run.BeginRunAsync(null);
            }

            await Task.Delay(1500);
            run = Object.FindAnyObjectByType<RunController>();
            player = Object.FindAnyObjectByType<PlayerCharacterInput>();
            log.AppendLine($"lap1 begin active={run.RunActive} index={run.CurrentChainIndex}");
            DumpLoader(log, run, "lap1-begin");

            // Teleport through early chain; stop once we have mid-chain coverage.
            for (var step = 0; step < 12; step++)
            {
                run = Object.FindAnyObjectByType<RunController>();
                player = Object.FindAnyObjectByType<PlayerCharacterInput>();
                if (run == null || run.RoomLoader == null || player == null)
                {
                    break;
                }

                var before = run.CurrentChainIndex;
                var next = before + 1;
                if (!run.RoomLoader.TryGet(next, out var module) || module == null)
                {
                    await InvokePrivateAsync(run, "EnsurePreloadWindowAsync");
                    if (!run.RoomLoader.TryGet(next, out module) || module == null)
                    {
                        log.AppendLine($"lap1 stuck before={before} missing next={next}");
                        break;
                    }
                }

                var target = module.PreviousCoupler != null
                    ? module.PreviousCoupler.Position + Vector3.up
                    : module.transform.position + Vector3.up;
                await TeleportAsync(player, target);
                await TeleportAsync(player, target + new Vector3(0.5f, 0f, 0f));
                await Task.Delay(900);

                run = Object.FindAnyObjectByType<RunController>();
                log.AppendLine($"lap1 step before={before} after={run.CurrentChainIndex} target={next}");
                if (run.CurrentChainIndex >= 8)
                {
                    break;
                }
            }

            run = Object.FindAnyObjectByType<RunController>();
            player = Object.FindAnyObjectByType<PlayerCharacterInput>();
            DumpLoader(log, run, "pre-reanchor");

            ForceBossVictory(run);
            await Task.Delay(300);

            // Load Boss→Gate→Hub walkout (or recover from eastmost), then enter/re-anchor.
            await InvokePrivateAsync(run, "EnsureTrailingHubAfterBossIfNeededAsync");
            await InvokePrivateAsync(run, "EnsureTrailingHubEastGateAsync");
            await Task.Delay(500);
            DumpLoader(log, run, "after-walkout-load");

            var trailing = 16;
            if (run.RoomLoader.TryGet(trailing, out var hub) && hub != null)
            {
                await TeleportAsync(player, hub.transform.position + Vector3.up);
                await TeleportAsync(player, hub.transform.position + new Vector3(0.5f, 1f, 0f));
                await Task.Delay(500);
            }
            else
            {
                log.AppendLine("WARN trailing Hub still missing after walkout load");
            }

            await InvokePrivateAsync(run, "OnTrailingHubEnteredAsync");
            log.AppendLine("invoked OnTrailingHubEnteredAsync");
            await Task.Delay(1500);

            run = Object.FindAnyObjectByType<RunController>();
            player = Object.FindAnyObjectByType<PlayerCharacterInput>();
            log.AppendLine(
                $"post-reanchor active={run.RunActive} index={run.CurrentChainIndex} " +
                $"eastPlug={run.RoomLoader.HasHubEastPlug}");
            DumpLoader(log, run, "post-reanchor");
            LogChainGaps(log, run, "post-reanchor");

            if (run.CurrentChainIndex != 0)
            {
                log.AppendLine($"FAIL expected re-anchor to index 0, got {run.CurrentChainIndex}");
            }

            // Start second run through Hub exit Gate.
            if (run.RoomLoader.TryGet(1, out var gate1) && gate1 != null)
            {
                await TeleportAsync(player, gate1.transform.position + Vector3.up);
                await TeleportAsync(player, gate1.transform.position + new Vector3(0.5f, 1f, 0f));
                await Task.Delay(1500);
            }

            run = Object.FindAnyObjectByType<RunController>();
            player = Object.FindAnyObjectByType<PlayerCharacterInput>();
            log.AppendLine($"lap2 afterGate active={run.RunActive} index={run.CurrentChainIndex}");
            DumpLoader(log, run, "lap2-afterGate");
            LogChainGaps(log, run, "lap2-afterGate");

            for (var step = 0; step < 6; step++)
            {
                run = Object.FindAnyObjectByType<RunController>();
                player = Object.FindAnyObjectByType<PlayerCharacterInput>();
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
                await TeleportAsync(player, target);
                await TeleportAsync(player, target + new Vector3(0.5f, 0f, 0f));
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
            var ok = run != null
                     && run.RunActive
                     && run.CurrentChainIndex >= 2
                     && run.CurrentChainIndex < 16
                     && finalGap <= 2f;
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

    private static void ForceBossVictory(RunController run)
    {
        var trackerBehaviour = Object.FindAnyObjectByType<RunEndTrackerBehaviour>();
        var tracker = trackerBehaviour != null ? trackerBehaviour.Tracker : null;
        if (tracker == null)
        {
            return;
        }

        var bossField = typeof(RunController).GetField(
            "bossEncounterReached",
            BindingFlags.Instance | BindingFlags.NonPublic);
        bossField?.SetValue(run, true);

        var pending = typeof(RunController).GetField(
            "pendingPostVictoryReanchor",
            BindingFlags.Instance | BindingFlags.NonPublic);
        pending?.SetValue(run, true);

        var complete = typeof(RunEndTracker).GetMethod(
            "CompleteBossVictory",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (complete != null)
        {
            complete.Invoke(tracker, null);
            return;
        }

        var endBoss = typeof(RunEndTracker).GetMethod(
            "NotifyBossCleared",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        endBoss?.Invoke(tracker, null);
    }

    private static async Task InvokePrivateAsync(RunController run, string methodName)
    {
        var method = typeof(RunController).GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.NonPublic);
        if (method == null)
        {
            return;
        }

        var result = method.Invoke(run, null);
        if (result is Task task)
        {
            await task;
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

    private static async Task TeleportAsync(PlayerCharacterInput player, Vector3 worldPos)
    {
        if (player == null || !player)
        {
            return;
        }

        if (player.TryGetComponent<KinematicCharacterController.KinematicCharacterMotor>(out var kcc))
        {
            kcc.SetPosition(worldPos);
        }
        else
        {
            player.transform.position = worldPos;
        }

        Physics.SyncTransforms();
        await Task.Delay(80);
    }
}
#endif
