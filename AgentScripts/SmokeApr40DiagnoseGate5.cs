#if UNITY_EDITOR
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Diagnose stuck advance at Horde_01 → Gate (index 4 → 5).
/// </summary>
public static class SmokeApr40DiagnoseGate5
{
    private const string LogPath = "/opt/cursor/artifacts/smoke-apr40-diagnose-gate5.log";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.isPlaying = false;
        }

        EditorSceneManager.OpenScene("Assets/Scenes/Hub.unity", OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
        EditorApplication.delayCall += () => _ = WaitAndProbeAsync();
        return "diagnose gate5 scheduled";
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

            await Task.Delay(1200);
            var run = Object.FindAnyObjectByType<RunController>();
            var motor = Object.FindAnyObjectByType<CharacterMovementController>();
            await TeleportAsync(motor, new Vector3(0f, 1f, 0f));
            if (run != null && !run.RunActive)
            {
                await run.BeginRunAsync(null);
            }

            await Task.Delay(1500);

            // Advance until index 4 or timeout.
            for (var i = 0; i < 8; i++)
            {
                run = Object.FindAnyObjectByType<RunController>();
                if (run == null || run.CurrentChainIndex >= 4)
                {
                    break;
                }

                var next = run.CurrentChainIndex + 1;
                if (!run.RoomLoader.TryGet(next, out var mod) || mod == null)
                {
                    break;
                }

                await TeleportAsync(motor, mod.transform.position + Vector3.up);
                await Task.Delay(1000);
            }

            run = Object.FindAnyObjectByType<RunController>();
            log.AppendLine($"at index={run.CurrentChainIndex}");
            DumpWireState(log, run, "before-gate5");

            if (!run.RoomLoader.TryGet(5, out var gateMod) || gateMod == null)
            {
                log.AppendLine("missing gate module at 5");
            }
            else
            {
                var gate = gateMod.GetComponentInChildren<Gate>(true);
                log.AppendLine(
                    $"gate5 pos={gateMod.transform.position} prev={(gateMod.PreviousCoupler != null ? gateMod.PreviousCoupler.Position.ToString() : "null")} " +
                    $"next={(gateMod.NextCoupler != null ? gateMod.NextCoupler.Position.ToString() : "null")} " +
                    $"gateComp={(gate != null)} throat={(gate != null && gate.ThroatTrigger != null)} " +
                    $"inThroat={(gate != null && gate.IsPlayerInThroat())}");

                await TeleportAsync(motor, gateMod.transform.position + Vector3.up);
                await Task.Delay(200);
                Physics.SyncTransforms();

                motor = Object.FindAnyObjectByType<CharacterMovementController>();
                var player = GameObject.FindGameObjectWithTag("Player");
                log.AppendLine(
                    $"afterTeleport playerTag={(player != null)} playerPos={(player != null ? player.transform.position.ToString() : "n/a")} " +
                    $"motor={(motor != null)} motorPos={(motor != null ? motor.transform.position.ToString() : "n/a")} " +
                    $"inThroat={(gate != null && gate.IsPlayerInThroat())}");

                // Manually invoke catch-up methods.
                InvokePrivate(run, "TryCatchUpWiredGateThroat");
                InvokePrivate(run, "TryCatchUpWiredRoomEnter");
                InvokePrivate(run, "TryCatchUpMissedAdvance");
                await Task.Delay(500);
                DumpWireState(log, run, "after-manual-catchup");

                // Wait for LateUpdates
                await Task.Delay(1500);
                DumpWireState(log, run, "after-wait");

                // Teleport onto previous coupler explicitly.
                if (gateMod.PreviousCoupler != null)
                {
                    await TeleportAsync(motor, gateMod.PreviousCoupler.Position + Vector3.up);
                    InvokePrivate(run, "TryCatchUpWiredGateThroat");
                    await Task.Delay(500);
                    DumpWireState(log, run, "after-prev-coupler");
                }

                // Teleport into throat collider bounds if present.
                if (gate != null && gate.ThroatTrigger != null)
                {
                    await TeleportAsync(motor, gate.ThroatTrigger.transform.position + Vector3.up * 0.5f);
                    log.AppendLine($"throatPos={gate.ThroatTrigger.transform.position} inThroat={gate.IsPlayerInThroat()}");
                    InvokePrivate(run, "TryCatchUpWiredGateThroat");
                    await Task.Delay(800);
                    DumpWireState(log, run, "after-throat");
                }
            }

            log.AppendLine($"RESULT index={run.CurrentChainIndex} {(run.CurrentChainIndex >= 5 ? "PASS" : "FAIL")}");
        }
        catch (System.Exception ex)
        {
            log.AppendLine("EXCEPTION " + ex);
        }
        finally
        {
            System.IO.File.WriteAllText(LogPath, log.ToString());
            Debug.Log("[SmokeApr40DiagnoseGate5]\n" + log);
            EditorApplication.isPlaying = false;
        }
    }

    private static void DumpWireState(StringBuilder log, RunController run, string label)
    {
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var t = typeof(RunController);
        var wiredTarget = (int)t.GetField("wiredAdvanceTargetIndex", flags).GetValue(run);
        var advance = (bool)t.GetField("advanceInProgress", flags).GetValue(run);
        var begin = (bool)t.GetField("beginInProgress", flags).GetValue(run);
        var reanchor = (bool)t.GetField("reanchorInProgress", flags).GetValue(run);
        var wiredGate = t.GetField("wiredGate", flags).GetValue(run) as Gate;
        var wiredRoom = t.GetField("wiredRoom", flags).GetValue(run);
        var playerRoot = t.GetField("playerRoot", flags).GetValue(run) as Transform;
        log.AppendLine(
            $"{label} index={run.CurrentChainIndex} wiredTarget={wiredTarget} adv={advance} begin={begin} reanchor={reanchor} " +
            $"wiredGate={(wiredGate != null)} wiredRoom={(wiredRoom != null)} playerRoot={(playerRoot != null)} " +
            $"runActive={run.RunActive}");
    }

    private static void InvokePrivate(object target, string methodName)
    {
        var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        method?.Invoke(target, null);
    }

    private static async Task TeleportAsync(CharacterMovementController motor, Vector3 worldPos)
    {
        if (motor == null)
        {
            return;
        }

        // Unity fake-null after destroy.
        if (!motor)
        {
            return;
        }

        if (motor.TryGetComponent<KinematicCharacterController.KinematicCharacterMotor>(out var kcc))
        {
            kcc.SetPosition(worldPos);
            Physics.SyncTransforms();
        }
        else
        {
            motor.transform.position = worldPos;
            Physics.SyncTransforms();
        }

        await Task.Delay(100);
    }
}
#endif
