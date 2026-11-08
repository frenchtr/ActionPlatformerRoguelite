using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Gap auto-clears on Activate: exit seal must open immediately, and the next room entrance too.
/// </summary>
public static class PlayModeSmokeDoorOpenOnClear
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        Time.timeScale = 1f;
        EditorApplication.isPaused = false;
        await Task.Yield();

        if (SceneManager.GetActiveScene().name == "Hub")
        {
            Object.FindFirstObjectByType<HubBeginRunTrigger>()?.BeginRun();
        }

        var run = Object.FindFirstObjectByType<RunController>();
        for (var i = 0; i < 120 && (run == null || run.ActiveRoom == null); i++)
        {
            await Task.Delay(50);
            run = Object.FindFirstObjectByType<RunController>();
        }

        var gap = run?.ActiveRoom;
        sb.AppendLine($"active={gap?.RoomType} state={gap?.State}");
        if (gap == null)
        {
            return sb.ToString();
        }

        sb.AppendLine($"gapExitSealed={gap.ExitSeal != null && gap.ExitSeal.IsSealed}");

        RoomController next = null;
        if (run.Loader != null && run.Loader.TryGet(1, out var loadedNext))
        {
            next = loadedNext;
        }

        sb.AppendLine($"next={(next != null ? next.RoomType.ToString() : "null")} nextEntranceSealed={(next?.EntranceSeal != null && next.EntranceSeal.IsSealed)}");

        // Walk into next room entrance to seal Gap exit behind.
        if (next != null)
        {
            var entrance = next.GetComponentInChildren<RoomEntranceTrigger>();
            var player = GameObject.FindGameObjectWithTag("Player");
            var motor = player != null
                ? player.GetComponent<KinematicCharacterController.KinematicCharacterMotor>()
                : null;
            if (entrance != null && motor != null)
            {
                motor.SetPosition(entrance.transform.position);
                Physics.SyncTransforms();
            }

            for (var i = 0; i < 60 && ReferenceEquals(run.ActiveRoom, gap); i++)
            {
                await Task.Delay(50);
            }

            sb.AppendLine($"afterEnterNext={run.ActiveRoom?.RoomType} gapExitSealedNow={gap.ExitSeal != null && gap.ExitSeal.IsSealed}");
        }

        return sb.ToString();
    }
}
