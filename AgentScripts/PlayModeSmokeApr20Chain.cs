using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Play Mode smoke: drives the APR-20 stub chain to boss clear and verifies the run ends.
/// Invoke while Play Mode is running on Hub or RunShell.
/// </summary>
public static class PlayModeSmokeApr20Chain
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
            for (var i = 0; i < 90 && Object.FindFirstObjectByType<RunController>() == null; i++)
            {
                await Task.Delay(100);
            }
        }

        var run = Object.FindFirstObjectByType<RunController>();
        var tracker = Object.FindFirstObjectByType<RunEndTrackerBehaviour>();
        sb.AppendLine($"run={(run != null)} tracker={(tracker != null)} scene={SceneManager.GetActiveScene().name}");
        if (run == null)
        {
            return sb.ToString();
        }

        for (var i = 0; i < 90 && run.ActiveRoom == null; i++)
        {
            await Task.Delay(100);
        }

        sb.AppendLine($"firstRoom={(run.ActiveRoom != null ? run.ActiveRoom.RoomType.ToString() : "null")}");

        var safety = 0;
        while (run.IsRunActive && safety++ < 20)
        {
            var room = run.ActiveRoom;
            if (room == null)
            {
                await Task.Delay(100);
                continue;
            }

            sb.AppendLine($"room[{safety}]={room.RoomType} state={room.State}");

            if (room.State == RoomSealState.Sealed)
            {
                KillClearTargets(room);
                for (var i = 0; i < 50 && room.State == RoomSealState.Sealed; i++)
                {
                    await Task.Delay(50);
                }

                sb.AppendLine($"  afterClear state={room.State}");
            }

            if (room.RoomType == RoomType.Boss)
            {
                for (var i = 0; i < 50 && run.IsRunActive; i++)
                {
                    await Task.Delay(50);
                }

                break;
            }

            if (room.State == RoomSealState.ExitOpen || room.State == RoomSealState.Cleared)
            {
                var player = GameObject.Find("PlayerCharacter");
                var trigger = room.GetComponentInChildren<RoomExitTrigger>();
                if (player != null && trigger != null)
                {
                    player.transform.position = trigger.transform.position;
                    Physics.SyncTransforms();
                }

                for (var i = 0; i < 80 && ReferenceEquals(run.ActiveRoom, room); i++)
                {
                    await Task.Delay(50);
                }

                sb.AppendLine($"  advanced={!ReferenceEquals(run.ActiveRoom, room)} next={(run.ActiveRoom != null ? run.ActiveRoom.RoomType.ToString() : "null")}");
            }
            else
            {
                break;
            }
        }

        sb.AppendLine($"runActive={run.IsRunActive}");
        sb.AppendLine($"trackerEnded={tracker?.Tracker?.HasEnded}");
        sb.AppendLine($"chainComplete={run.Chain?.IsComplete}");
        sb.AppendLine($"loadedScenes={SceneManager.sceneCount}");
        for (var i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            sb.AppendLine($"  scene[{i}]={scene.name} loaded={scene.isLoaded}");
        }

        return sb.ToString();
    }

    private static void KillClearTargets(RoomController room)
    {
        var targets = room.GetComponentsInChildren<RoomClearTarget>(true);
        for (var i = 0; i < targets.Length; i++)
        {
            var health = targets[i].GetComponent<HealthBehaviour>();
            if (health?.Health == null)
            {
                continue;
            }

            var amount = health.Health.Current.Value;
            if (amount > 0f)
            {
                health.Health.TakeDamage(null, amount, null);
            }
        }
    }
}
