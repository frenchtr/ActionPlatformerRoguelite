#if UNITY_EDITOR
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
/// APR-40 play-mode smoke: begin run, thrash the wired next Gate throat with multi-pass
/// teleports, confirm chain index advances and chain-indexed modules stay coupler-aligned.
/// </summary>
public static class SmokeApr40Progression
{
    private const string LogPath = "/opt/cursor/artifacts/smoke-apr40-progression.log";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.isPlaying = false;
        }

        EditorSceneManager.OpenScene("Assets/Scenes/Hub.unity", OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
        EditorApplication.delayCall += () => _ = WaitAndProbeAsync();
        return "entered play mode; APR-40 progression probe scheduled";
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
            log.AppendLine($"start player={(motor != null)} run={(run != null)} active={(run != null && run.RunActive)} index={(run?.CurrentChainIndex ?? -1)}");

            await TeleportAsync(motor, new Vector3(0f, 1f, 0f));

            if (run != null && !run.RunActive)
            {
                await run.BeginRunAsync(null);
            }

            await Task.Delay(2000);
            run = Object.FindAnyObjectByType<RunController>();
            log.AppendLine($"afterBegin active={(run != null && run.RunActive)} index={(run?.CurrentChainIndex ?? -1)} loaded={CountLoaded()}");

            // Thrash the next chain Gate (index current+1) with double teleports to stress advance locking.
            for (var step = 0; step < 4; step++)
            {
                run = Object.FindAnyObjectByType<RunController>();
                if (run == null || run.RoomLoader == null)
                {
                    log.AppendLine($"step{step} missingRun");
                    break;
                }

                var before = run.CurrentChainIndex;
                var nextIndex = before + 1;
                if (!run.RoomLoader.TryGet(nextIndex, out var nextModule) || nextModule == null)
                {
                    log.AppendLine($"step{step} missingNext index={nextIndex}");
                    break;
                }

                // Prefer the west coupler / throat so Gate catch-up sees the live motor on-module.
                var target = nextModule.PreviousCoupler != null
                    ? nextModule.PreviousCoupler.Position + Vector3.up
                    : nextModule.transform.position + Vector3.up;
                await TeleportAsync(motor, target);
                await TeleportAsync(motor, target + new Vector3(0.5f, 0f, 0f));
                await Task.Delay(1500);

                run = Object.FindAnyObjectByType<RunController>();
                var after = run != null ? run.CurrentChainIndex : -1;
                log.AppendLine(
                    $"step{step} before={before} after={after} next={nextIndex} " +
                    $"loaded={CountLoaded()} nextAt={nextModule.transform.position}");
                LogChainCouplerGaps(log, run, $"step{step}");
            }

            run = Object.FindAnyObjectByType<RunController>();
            var loader = run != null ? run.RoomLoader : null;
            var maxGap = MaxChainCouplerGap(run);
            log.AppendLine(
                $"final index={(run?.CurrentChainIndex ?? -1)} loaded={(loader != null ? loader.LoadedCount : -1)} " +
                $"eastPlug={(loader != null && loader.HasHubEastPlug)} maxChainGap={maxGap:F3}");

            ok = run != null && run.RunActive && run.CurrentChainIndex >= 2 && maxGap <= 2f;
            log.AppendLine($"RESULT={(ok ? "PASS" : "FAIL")}");
        }
        catch (System.Exception ex)
        {
            log.AppendLine("EXCEPTION " + ex);
        }
        finally
        {
            System.IO.File.WriteAllText(LogPath, log.ToString());
            Debug.Log("[SmokeApr40Progression]\n" + log);
            EditorApplication.isPlaying = false;
        }
    }

    private static float MaxChainCouplerGap(RunController run)
    {
        if (run == null || run.RoomLoader == null)
        {
            return float.PositiveInfinity;
        }

        var max = 0f;
        LevelModule previous = null;
        for (var index = 0; index < 32; index++)
        {
            if (!run.RoomLoader.TryGet(index, out var module) || module == null)
            {
                continue;
            }

            if (previous != null
                && previous.NextCoupler != null
                && module.PreviousCoupler != null)
            {
                var gap = Vector3.Distance(previous.NextCoupler.Position, module.PreviousCoupler.Position);
                if (gap > max)
                {
                    max = gap;
                }
            }

            previous = module;
        }

        return max;
    }

    private static void LogChainCouplerGaps(StringBuilder log, RunController run, string label)
    {
        if (run == null || run.RoomLoader == null)
        {
            return;
        }

        LevelModule previous = null;
        var previousIndex = -1;
        for (var index = 0; index < 32; index++)
        {
            if (!run.RoomLoader.TryGet(index, out var module) || module == null)
            {
                continue;
            }

            if (previous != null
                && previous.NextCoupler != null
                && module.PreviousCoupler != null)
            {
                var gap = Vector3.Distance(previous.NextCoupler.Position, module.PreviousCoupler.Position);
                log.AppendLine($"{label} gap {previousIndex}->{index}={gap:F3}");
            }

            previous = module;
            previousIndex = index;
        }
    }

    private static int CountLoaded()
    {
        var count = 0;
        for (var i = 0; i < SceneManager.sceneCount; i++)
        {
            if (SceneManager.GetSceneAt(i).isLoaded)
            {
                count++;
            }
        }

        return count;
    }

    private static async Task TeleportAsync(CharacterMovementController motor, Vector3 worldPos)
    {
        if (motor == null)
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
        await Task.Delay(100);
    }
}
#endif
