#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Regression: enter preloaded Horde_02 while chain index is still on Horde_01 (skipped Gate throat).
/// Catch-up must advance the index and load Gate@5 so the east exit is not void.
/// unity command script run --file AgentScripts/StuckIndexHorde02.cs --entry StuckIndexHorde02.Run
/// </summary>
public static class StuckIndexHorde02
{
    private const string LogPath = "/opt/cursor/artifacts/smoke-stuck-index-horde02.log";
    private const string PngPath = "/opt/cursor/artifacts/stuck-index-horde02-after-fix.png";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.isPlaying = false;
        }

        EditorSceneManager.OpenScene("Assets/Scenes/Hub.unity", OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
        EditorApplication.delayCall += () => _ = GoAsync();
        return "scheduled";
    }

    private static async Task GoAsync()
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
            if (motor != null)
            {
                await TeleportAsync(motor, new Vector3(0f, 1f, 0f));
            }

            if (run != null && !run.RunActive)
            {
                await run.BeginRunAsync(null);
            }

            await Task.Delay(2000);

            await StepToAsync(log, motor, 1);
            await StepToAsync(log, motor, 2);
            run = Object.FindAnyObjectByType<RunController>();
            log.AppendLine($"atHorde01 index={run.CurrentChainIndex} loaded={DumpLoaded(run)}");

            LevelModule horde2 = null;
            for (var i = 0; i < 40; i++)
            {
                run = Object.FindAnyObjectByType<RunController>();
                if (run.RoomLoader.TryGet(4, out horde2) && horde2 != null)
                {
                    break;
                }

                await Task.Delay(100);
            }

            if (horde2 == null)
            {
                throw new System.InvalidOperationException("Horde_02 not preloaded at index 2");
            }

            await TeleportAsync(motor, horde2.transform.position + Vector3.up);

            // Before catch-up settles, index may still be 2 with no Gate@5.
            await Task.Delay(200);
            run = Object.FindAnyObjectByType<RunController>();
            var earlyGate5 = run.RoomLoader.TryGet(5, out _);
            log.AppendLine($"justEnteredHorde02 index={run.CurrentChainIndex} hasGate5={earlyGate5}");

            // Allow LateUpdate catch-up + preload.
            for (var i = 0; i < 60; i++)
            {
                run = Object.FindAnyObjectByType<RunController>();
                if (run.CurrentChainIndex >= 4 && run.RoomLoader.TryGet(5, out _))
                {
                    break;
                }

                await Task.Delay(100);
            }

            run = Object.FindAnyObjectByType<RunController>();
            RoomWaveDirector director = null;
            foreach (var candidate in Object.FindObjectsByType<RoomWaveDirector>(FindObjectsInactive.Exclude))
            {
                if (candidate.gameObject.scene.name == "Horde_02")
                {
                    director = candidate;
                    break;
                }
            }

            var hasGate5 = run.RoomLoader.TryGet(5, out var gate5) && gate5 != null;
            log.AppendLine(
                $"afterCatchUp index={run.CurrentChainIndex} begun={director?.HasBegun} " +
                $"alive={director?.AliveCount} hasGate5={hasGate5} loaded={DumpLoaded(run)}");

            var east = horde2.NextCoupler.Position + Vector3.up + Vector3.right * 8f;
            await TeleportAsync(motor, east);
            await Task.Delay(500);
            run = Object.FindAnyObjectByType<RunController>();
            hasGate5 = run.RoomLoader.TryGet(5, out gate5) && gate5 != null;
            var feet = RaycastFeet(motor.transform.position);
            log.AppendLine(
                $"pastEast index={run.CurrentChainIndex} hasGate5={hasGate5} " +
                $"player={motor.transform.position} feet={feet} loaded={DumpLoaded(run)}");

            ScreenCapture.CaptureScreenshot(PngPath);
            await Task.Delay(400);

            var onGateFloor = feet.Contains("Gate");
            var pass = run.CurrentChainIndex >= 4 && hasGate5 && onGateFloor;
            log.AppendLine($"pass={pass} (need index>=4, Gate@5, feet on Gate)");
            File.WriteAllText(LogPath, log.ToString());
            Debug.Log($"[StuckIndexHorde02]\n{log}");

            if (!pass)
            {
                throw new System.InvalidOperationException("Stuck-index catch-up failed.\n" + log);
            }
        }
        catch (System.Exception ex)
        {
            log.AppendLine($"EXCEPTION: {ex}");
            File.WriteAllText(LogPath, log.ToString());
            Debug.LogException(ex);
        }
        finally
        {
            EditorApplication.isPlaying = false;
        }
    }

    private static async Task StepToAsync(StringBuilder log, CharacterMovementController motor, int idx)
    {
        LevelModule mod = null;
        RunController run = null;
        for (var i = 0; i < 50; i++)
        {
            run = Object.FindAnyObjectByType<RunController>();
            if (run.RoomLoader.TryGet(idx, out mod) && mod != null)
            {
                break;
            }

            await Task.Delay(100);
        }

        var target = mod.transform.position + Vector3.up;
        var gate = mod.GetComponentInChildren<Gate>(true);
        if (gate != null && gate.ThroatTrigger != null)
        {
            target = gate.ThroatTrigger.transform.position;
        }

        await TeleportAsync(motor, target);
        await Task.Delay(1200);
        for (var i = 0; i < 30; i++)
        {
            run = Object.FindAnyObjectByType<RunController>();
            if (run.CurrentChainIndex >= idx)
            {
                break;
            }

            await Task.Delay(100);
        }

        log.AppendLine($"step {idx} -> {run.CurrentChainIndex}");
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

    private static string DumpLoaded(RunController run)
    {
        var parts = new List<string>();
        for (var i = 0; i < 15; i++)
        {
            if (run.RoomLoader.TryGet(i, out var module) && module != null)
            {
                parts.Add($"{i}:{module.gameObject.scene.name}@{module.transform.position.x:F0}");
            }
        }

        return string.Join(",", parts);
    }

    private static string RaycastFeet(Vector3 pos)
    {
        if (Physics.Raycast(pos + Vector3.up, Vector3.down, out var hit, 5f, ~0, QueryTriggerInteraction.Ignore))
        {
            return $"{hit.collider.name}@{hit.collider.transform.root.name}";
        }

        return "NONE";
    }
}
#endif
