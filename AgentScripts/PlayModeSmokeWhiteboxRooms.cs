using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Play Mode: Hub begin → gap whitebox → first horde, plus jump/wall-jump escape probes.
/// </summary>
public static class PlayModeSmokeWhiteboxRooms
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        Time.timeScale = 1f;
        UnityEditor.EditorApplication.isPaused = false;
        await Task.Yield();

        if (SceneManager.GetActiveScene().name == "Hub")
        {
            var begin = Object.FindFirstObjectByType<HubBeginRunTrigger>();
            sb.AppendLine($"hubBegin={(begin != null)}");
            begin?.BeginRun();
            for (var i = 0; i < 90 && Object.FindFirstObjectByType<RunController>()?.ActiveRoom == null; i++)
            {
                await Task.Delay(100);
            }
        }

        var run = Object.FindFirstObjectByType<RunController>();
        var player = Object.FindFirstObjectByType<CharacterMovementController>();
        sb.AppendLine($"run={(run != null)} player={(player != null)} scene={SceneManager.GetActiveScene().name}");
        if (run == null || player == null)
        {
            return sb.ToString();
        }

        for (var i = 0; i < 50 && run.ActiveRoom == null; i++)
        {
            await Task.Delay(100);
        }

        var room = run.ActiveRoom;
        sb.AppendLine($"firstRoom={(room != null ? room.RoomType.ToString() : "null")} state={(room != null ? room.State.ToString() : "n/a")}");

        // Camera follow: VCam should have unpacked and tracking player.
        var vcam = Object.FindFirstObjectByType<Unity.Cinemachine.CinemachineCamera>();
        sb.AppendLine($"vcam={(vcam != null)} tracking={(vcam != null && vcam.Target.TrackingTarget != null ? vcam.Target.TrackingTarget.name : "null")} parent={(vcam != null && vcam.transform.parent != null ? vcam.transform.parent.name : "null")}");

        // Escape probe: try to jump above ceiling height from floor.
        var startY = player.transform.position.y;
        player.transform.position = new Vector3(player.transform.position.x, 0f, 0f);
        Physics.SyncTransforms();
        await Task.Delay(100);

        // Teleport upward as a worst-case probe past jump apex into ceiling band.
        player.transform.position = new Vector3(player.transform.position.x, 5.5f, 0f);
        Physics.SyncTransforms();
        await Task.Delay(200);
        sb.AppendLine($"escapeProbeY={player.transform.position.y:F2} startY={startY:F2}");

        // Traverse gap if present.
        if (room != null && room.RoomType == RoomType.Gap)
        {
            for (var i = 0; i < 40 && room.State == RoomSealState.Sealed; i++)
            {
                await Task.Delay(50);
            }

            sb.AppendLine($"gapState={room.State}");
            if (room.ExitAnchor != null)
            {
                player.transform.position = room.ExitAnchor.position + Vector3.right;
                var trigger = room.GetComponentInChildren<RoomExitTrigger>();
                if (trigger != null)
                {
                    player.transform.position = trigger.transform.position;
                }

                Physics.SyncTransforms();
            }

            for (var i = 0; i < 80 && ReferenceEquals(run.ActiveRoom, room); i++)
            {
                await Task.Delay(50);
            }

            sb.AppendLine($"afterGap={(run.ActiveRoom != null ? run.ActiveRoom.RoomType.ToString() : "null")}");
        }

        // Shell presence: floors/ceilings named.
        var floors = GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None);
        var floorCount = 0;
        var ceilingCount = 0;
        foreach (var t in floors)
        {
            if (t.name == "Floor")
            {
                floorCount++;
            }

            if (t.name == "Ceiling")
            {
                ceilingCount++;
            }
        }

        sb.AppendLine($"floors={floorCount} ceilings={ceilingCount}");
        return sb.ToString();
    }
}
