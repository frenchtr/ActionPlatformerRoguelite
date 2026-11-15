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

/// <summary>
/// At Horde_01 (index 2), Horde_02 is prefetched — the following Gate@5 must already be loaded
/// so fighting / walking in Horde_02 cannot open into void before catch-up.
/// unity command script run --file AgentScripts/SmokeEagerGateAfterHorde.cs --entry SmokeEagerGateAfterHorde.Run
/// </summary>
public static class SmokeEagerGateAfterHorde
{
    private const string LogPath = "/opt/cursor/artifacts/smoke-eager-gate-after-horde.log";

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
                motor.transform.position = new Vector3(0f, 1f, 0f);
                if (motor.TryGetComponent<KinematicCharacterController.KinematicCharacterMotor>(out var kcc))
                {
                    kcc.SetPosition(new Vector3(0f, 1f, 0f));
                }
            }

            if (run != null && !run.RunActive)
            {
                await run.BeginRunAsync(null);
            }

            await Task.Delay(1500);

            await StepToAsync(log, 1);
            await StepToAsync(log, 2);
            run = Object.FindAnyObjectByType<RunController>();

            var hasHorde2 = run.RoomLoader.TryGet(4, out var horde2) && horde2 != null;
            var hasGate5 = run.RoomLoader.TryGet(5, out var gate5) && gate5 != null;
            var hasElite6 = run.RoomLoader.TryGet(6, out var elite6) && elite6 != null;
            log.AppendLine(
                $"atHorde01 index={run.CurrentChainIndex} hasHorde2={hasHorde2} hasGate5={hasGate5} hasElite6={hasElite6} " +
                $"horde2={(hasHorde2 ? horde2.transform.position.ToString("F1") : "n/a")} " +
                $"gate5={(hasGate5 ? gate5.transform.position.ToString("F1") : "n/a")} " +
                $"elite6={(hasElite6 ? elite6.transform.position.ToString("F1") : "n/a")}");

            // Enter Horde_02 without waiting for throat advance; Gate@5 + Elite@6 must already exist
            // so the chain never ends at a Gate with void beyond.
            if (!hasHorde2)
            {
                throw new System.InvalidOperationException("Horde_02 not prefetched at index 2");
            }

            motor = Object.FindAnyObjectByType<CharacterMovementController>();
            var pos = horde2.transform.position + Vector3.up;
            motor.transform.position = pos;
            if (motor.TryGetComponent<KinematicCharacterController.KinematicCharacterMotor>(out var motorKcc))
            {
                motorKcc.SetPosition(pos);
            }

            await Task.Delay(300);
            run = Object.FindAnyObjectByType<RunController>();
            hasGate5 = run.RoomLoader.TryGet(5, out gate5) && gate5 != null;
            hasElite6 = run.RoomLoader.TryGet(6, out elite6) && elite6 != null;
            log.AppendLine($"inHorde02Early index={run.CurrentChainIndex} hasGate5={hasGate5} hasElite6={hasElite6}");

            var east = horde2.NextCoupler.Position + Vector3.up + Vector3.right * 6f;
            motor.transform.position = east;
            if (motor.TryGetComponent<KinematicCharacterController.KinematicCharacterMotor>(out motorKcc))
            {
                motorKcc.SetPosition(east);
            }

            await Task.Delay(400);
            var feetGate = RaycastFeet(motor.transform.position);
            log.AppendLine($"pastHordeEastFeet={feetGate} player={motor.transform.position}");

            // Walk past Gate@5 into Elite — must not be void (user Scene view regression).
            LevelModule gateMod = null;
            run.RoomLoader.TryGet(5, out gateMod);
            var pastGate = (gateMod != null ? gateMod.NextCoupler.Position : east + Vector3.right * 20f)
                + Vector3.up + Vector3.right * 4f;
            motor.transform.position = pastGate;
            if (motor.TryGetComponent<KinematicCharacterController.KinematicCharacterMotor>(out motorKcc))
            {
                motorKcc.SetPosition(pastGate);
            }

            await Task.Delay(500);
            var feetElite = RaycastFeet(motor.transform.position);
            run = Object.FindAnyObjectByType<RunController>();
            hasElite6 = run.RoomLoader.TryGet(6, out elite6) && elite6 != null;
            log.AppendLine(
                $"pastGate5Feet={feetElite} hasElite6={hasElite6} index={run.CurrentChainIndex} " +
                $"player={motor.transform.position}");

            var pass = hasGate5 && hasElite6 && feetGate.Contains("Gate")
                && (feetElite.Contains("Elite") || feetElite.Contains("Gate") || feetElite.Contains("Room"));
            log.AppendLine($"pass={pass}");
            File.WriteAllText(LogPath, log.ToString());
            Debug.Log($"[SmokeEagerGateAfterHorde]\n{log}");
            if (!pass)
            {
                throw new System.InvalidOperationException("Eager Gate@5/Elite@6 missing — chain ends at Gate.\n" + log);
            }
        }
        catch (System.Exception ex)
        {
            log.AppendLine("EXCEPTION: " + ex);
            File.WriteAllText(LogPath, log.ToString());
            Debug.LogException(ex);
        }
        finally
        {
            EditorApplication.isPlaying = false;
        }
    }

    private static async Task StepToAsync(StringBuilder log, int idx)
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

        var motor = Object.FindAnyObjectByType<CharacterMovementController>();
        motor.transform.position = target;
        if (motor.TryGetComponent<KinematicCharacterController.KinematicCharacterMotor>(out var kcc))
        {
            kcc.SetPosition(target);
        }

        await Task.Delay(1200);
        for (var i = 0; i < 40; i++)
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
