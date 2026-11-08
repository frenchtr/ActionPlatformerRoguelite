using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;
using UnityEngine;

public static class PlayModeSmokeRoomClearEndsRun
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        await Task.Yield();
        Time.timeScale = 1f;
        UnityEditor.EditorApplication.isPaused = false;

        var tracker = Object.FindFirstObjectByType<RunEndTrackerBehaviour>();
        var busAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(
            "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset");
        ISignalBus bus = busAsset;
        var bossLeft = Object.FindObjectsByType<BossMarker>(FindObjectsSortMode.None).Length;
        sb.AppendLine($"tracker={(tracker != null)} bossMarkers={bossLeft}");

        RunEndedSignal? ended = null;
        void OnEnded(RunEndedSignal s) => ended = s;
        bus.Subscribe<RunEndedSignal>(OnEnded);

        bus.Publish(new RoomClearedSignal { RoomId = "FirstArena" });
        await Task.Delay(300);

        bus.Unsubscribe<RunEndedSignal>(OnEnded);
        sb.AppendLine($"hasEnded={tracker?.Tracker?.HasEnded}");
        sb.AppendLine($"outcome={(ended.HasValue ? ended.Value.Outcome.ToString() : "none")}");
        sb.AppendLine($"currency={(ended.HasValue ? ended.Value.Summary.CurrencyEarned.ToString() : "n/a")}");
        return sb.ToString();
    }
}
