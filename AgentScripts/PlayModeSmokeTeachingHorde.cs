using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Play Mode smoke for APR-11: Hub/RunShell → Gap → TeachingHorde small wave → clear → next Horde.
/// Does not end the run on teaching clear.
/// </summary>
public static class PlayModeSmokeTeachingHorde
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
            for (var i = 0; i < 90 && Object.FindFirstObjectByType<RunController>()?.IsRunActive != true; i++)
            {
                await Task.Delay(100);
            }
        }

        var run = Object.FindFirstObjectByType<RunController>();
        var tracker = Object.FindFirstObjectByType<RunEndTrackerBehaviour>();
        sb.AppendLine($"run={(run != null)} active={run?.IsRunActive} scene={SceneManager.GetActiveScene().name}");
        if (run == null)
        {
            return sb.ToString();
        }

        for (var i = 0; i < 90 && run.ActiveRoom == null; i++)
        {
            await Task.Delay(100);
        }

        // Gap auto-clears — walk out into TeachingHorde.
        await AdvanceThroughCurrentExit(run, sb, "gap");

        var teaching = run.ActiveRoom;
        sb.AppendLine(
            $"teachingRoomId={teaching?.name} type={teaching?.RoomType} state={teaching?.State}");

        var director = Object.FindFirstObjectByType<RoomWaveDirector>();
        sb.AppendLine(
            $"director={(director != null)} roomId={(director != null ? GetRoomId(director) : "null")} " +
            $"endless={director?.EndlessMode} wave={director?.WaveIndex}");

        // Wait for the teaching wave to spawn (0.5s delay + buffer).
        for (var i = 0; i < 40 && (director == null || director.AliveCount <= 0); i++)
        {
            await Task.Delay(100);
            director = Object.FindFirstObjectByType<RoomWaveDirector>();
        }

        sb.AppendLine($"aliveAfterSpawn={director?.AliveCount} waveIndex={director?.WaveIndex}");

        KillLivingHealthInRoom(teaching);
        for (var i = 0; i < 80 && teaching != null && teaching.State == RoomSealState.Sealed; i++)
        {
            // Keep killing in case staggered deaths / late spawns.
            KillLivingHealthInRoom(teaching);
            await Task.Delay(50);
        }

        sb.AppendLine($"afterClear state={teaching?.State} directorCleared={director?.IsCleared}");
        sb.AppendLine($"runStillActive={run.IsRunActive} trackerEnded={tracker?.Tracker?.HasEnded}");

        if (teaching != null && (teaching.State == RoomSealState.ExitOpen || teaching.State == RoomSealState.Cleared))
        {
            await AdvanceThroughCurrentExit(run, sb, "teaching");
        }

        sb.AppendLine(
            $"nextRoom={run.ActiveRoom?.RoomType} nextId={run.ActiveRoom?.name} " +
            $"runActive={run.IsRunActive} trackerEnded={tracker?.Tracker?.HasEnded}");

        for (var i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            sb.AppendLine($"scene[{i}]={scene.name} loaded={scene.isLoaded}");
        }

        return sb.ToString();
    }

    private static async Task AdvanceThroughCurrentExit(RunController run, StringBuilder sb, string label)
    {
        var room = run.ActiveRoom;
        if (room == null)
        {
            return;
        }

        // Gap / auto-clear may already be ExitOpen; stub rooms may need a kill.
        if (room.State == RoomSealState.Sealed)
        {
            KillLivingHealthInRoom(room);
            for (var i = 0; i < 40 && room.State == RoomSealState.Sealed; i++)
            {
                await Task.Delay(50);
            }
        }

        sb.AppendLine($"{label} state={room.State}");

        var player = GameObject.Find("PlayerCharacter");
        var trigger = room.GetComponentInChildren<RoomExitTrigger>();
        if (player != null && trigger != null &&
            (room.State == RoomSealState.ExitOpen || room.State == RoomSealState.Cleared))
        {
            player.transform.position = trigger.transform.position;
            Physics.SyncTransforms();
        }

        for (var i = 0; i < 80 && ReferenceEquals(run.ActiveRoom, room); i++)
        {
            await Task.Delay(50);
        }

        sb.AppendLine(
            $"{label} advanced={!ReferenceEquals(run.ActiveRoom, room)} " +
            $"next={run.ActiveRoom?.RoomType}");
    }

    private static void KillLivingHealthInRoom(RoomController room)
    {
        if (room == null)
        {
            return;
        }

        var healths = room.GetComponentsInChildren<HealthBehaviour>(true);
        for (var i = 0; i < healths.Length; i++)
        {
            var healthBehaviour = healths[i];
            if (healthBehaviour == null || healthBehaviour.Health == null)
            {
                continue;
            }

            // Never kill the player through this helper.
            if (healthBehaviour.CompareTag("Player") || healthBehaviour.gameObject.name.Contains("Player"))
            {
                continue;
            }

            var amount = healthBehaviour.Health.Current.Value;
            if (amount > 0f)
            {
                healthBehaviour.Health.TakeDamage(null, amount, null);
            }
        }

        // Also kill any wave-spawned enemies parented outside the room root.
        var directors = Object.FindObjectsByType<RoomWaveDirector>(FindObjectsSortMode.None);
        for (var d = 0; d < directors.Length; d++)
        {
            // Spawns are not parented under the director; kill all non-player HealthBehaviour in scene.
        }

        var all = Object.FindObjectsByType<HealthBehaviour>(FindObjectsSortMode.None);
        for (var i = 0; i < all.Length; i++)
        {
            var healthBehaviour = all[i];
            if (healthBehaviour == null || healthBehaviour.Health == null)
            {
                continue;
            }

            if (healthBehaviour.CompareTag("Player") || healthBehaviour.gameObject.name.Contains("Player"))
            {
                continue;
            }

            var amount = healthBehaviour.Health.Current.Value;
            if (amount > 0f)
            {
                healthBehaviour.Health.TakeDamage(null, amount, null);
            }
        }
    }

    private static string GetRoomId(RoomWaveDirector director)
    {
        var so = new UnityEditor.SerializedObject(director);
        return so.FindProperty("roomId")?.stringValue ?? "?";
    }
}
