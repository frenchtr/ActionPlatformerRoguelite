using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Verifies begin-run preloads current + 3 ahead, and Gap floor is large.
/// </summary>
public static class PlayModeSmokePreloadWindow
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
        for (var i = 0; i < 200 && (run == null || run.ActiveRoom == null || run.Loader == null); i++)
        {
            await Task.Delay(50);
            run = Object.FindFirstObjectByType<RunController>();
        }

        if (run == null || run.Loader == null)
        {
            sb.AppendLine("run=null");
            return sb.ToString();
        }

        // Wait for ahead loads to settle.
        for (var i = 0; i < 120 && run.Loader.LoadedCount < 4; i++)
        {
            await Task.Delay(50);
        }

        sb.AppendLine($"active={run.ActiveRoom?.RoomType} loaded={run.Loader.LoadedCount} indices={string.Join(",", run.Loader.LoadedIndices)}");
        sb.AppendLine($"expectAhead={RunController.PreloadAhead} keepBehind={RunController.KeepBehind}");

        var floor = GameObject.Find("Floor");
        if (floor != null)
        {
            var mf = floor.GetComponent<MeshFilter>();
            var size = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.size : Vector3.zero;
            sb.AppendLine($"firstFloorSize={size}");
        }

        // Advance Gap → Horde via exit; next rooms should already be loaded.
        var gap = run.ActiveRoom;
        if (gap != null && gap.RoomType == RoomType.Gap && gap.State == RoomSealState.ExitOpen)
        {
            var trigger = gap.GetComponentInChildren<RoomExitTrigger>();
            if (trigger != null)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    player.transform.position = trigger.transform.position;
                    Physics.SyncTransforms();
                }
            }

            for (var i = 0; i < 100 && ReferenceEquals(run.ActiveRoom, gap); i++)
            {
                await Task.Delay(50);
            }

            for (var i = 0; i < 80; i++)
            {
                await Task.Delay(50);
            }

            sb.AppendLine($"afterGap={run.ActiveRoom?.RoomType} loaded={run.Loader.LoadedCount} indices={string.Join(",", run.Loader.LoadedIndices)}");
        }

        return sb.ToString();
    }
}
