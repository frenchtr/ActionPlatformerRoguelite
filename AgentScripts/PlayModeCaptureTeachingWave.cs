using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

/// <summary>
/// Advances Hub → Gap → TeachingHorde and waits until the teaching wave has spawned.
/// </summary>
public static class PlayModeCaptureTeachingWave
{
    public static async Task<string> Run()
    {
        Time.timeScale = 1f;
        UnityEditor.EditorApplication.isPaused = false;

        var begin = Object.FindFirstObjectByType<HubBeginRunTrigger>();
        begin?.BeginRun();
        for (var i = 0; i < 90 && Object.FindFirstObjectByType<RunController>()?.ActiveRoom == null; i++)
        {
            await Task.Delay(100);
        }

        var run = Object.FindFirstObjectByType<RunController>();
        if (run?.ActiveRoom == null)
        {
            return "no-active-room";
        }

        var gap = run.ActiveRoom;
        var player = GameObject.Find("PlayerCharacter");
        var trigger = gap.GetComponentInChildren<RoomExitTrigger>();
        if (player != null && trigger != null)
        {
            player.transform.position = trigger.transform.position;
            Physics.SyncTransforms();
        }

        for (var i = 0; i < 80 && ReferenceEquals(run.ActiveRoom, gap); i++)
        {
            await Task.Delay(50);
        }

        RoomWaveDirector director = null;
        for (var i = 0; i < 50; i++)
        {
            director = Object.FindFirstObjectByType<RoomWaveDirector>();
            if (director != null && director.AliveCount > 0)
            {
                break;
            }

            await Task.Delay(100);
        }

        return $"room={run.ActiveRoom?.name} alive={director?.AliveCount} state={run.ActiveRoom?.State}";
    }
}
