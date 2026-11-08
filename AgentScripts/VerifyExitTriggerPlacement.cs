using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class VerifyExitTriggerPlacement
{
    public static string InspectGapScene()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Run/Rooms/GapStub.unity", OpenSceneMode.Single);
        var room = Object.FindFirstObjectByType<RoomController>();
        var trigger = Object.FindFirstObjectByType<RoomExitTrigger>();
        var floor = GameObject.Find("Floor");
        var sb = new StringBuilder();
        var floorSize = floor != null && floor.GetComponent<MeshFilter>() != null
            ? floor.GetComponent<MeshFilter>().sharedMesh.bounds.size
            : Vector3.zero;
        var floorMaxX = floor != null ? floor.transform.position.x + floorSize.x * 0.5f : 0f;
        sb.AppendLine($"floorMaxX={floorMaxX:F2} floorSize={floorSize}");
        if (trigger != null)
        {
            var box = trigger.GetComponent<BoxCollider>();
            var minX = trigger.transform.position.x - box.size.x * 0.5f;
            var maxX = trigger.transform.position.x + box.size.x * 0.5f;
            sb.AppendLine($"triggerPos={trigger.transform.position} size={box.size} spanX=[{minX:F2},{maxX:F2}]");
            sb.AppendLine($"onFloor={maxX <= floorMaxX + 0.01f}");
        }

        if (room != null && room.ExitAnchor != null)
        {
            sb.AppendLine($"exitAnchor={room.ExitAnchor.position}");
        }

        return sb.ToString();
    }

    public static async Task<string> PlayModeCross()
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
        sb.AppendLine($"room={gap?.RoomType} state={gap?.State}");
        var trigger = gap != null ? gap.GetComponentInChildren<RoomExitTrigger>() : null;
        var player = GameObject.FindGameObjectWithTag("Player");
        if (trigger == null || player == null)
        {
            sb.AppendLine("missing trigger or player");
            return sb.ToString();
        }

        sb.AppendLine($"triggerPos={trigger.transform.position}");
        player.transform.position = trigger.transform.position;
        Physics.SyncTransforms();

        for (var i = 0; i < 60 && ReferenceEquals(run.ActiveRoom, gap); i++)
        {
            await Task.Delay(50);
        }

        sb.AppendLine($"afterStandInTrigger={run.ActiveRoom?.RoomType} same={(ReferenceEquals(run.ActiveRoom, gap))}");
        return sb.ToString();
    }
}
