using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.RunSummary;
using UnityEngine;

public static class PlayModeSmokeSummaryAfterClear
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        await Task.Yield();

        // Dismiss offering if it paused the run at start.
        var root = Object.FindFirstObjectByType<UIRoot>();
        var offering = Object.FindFirstObjectByType<OfferingScreen>(FindObjectsInactive.Include);
        if (root != null && offering != null && offering.IsVisible)
        {
            root.Controller.PopOverlay(offering);
        }

        Time.timeScale = 1f;
        UnityEditor.EditorApplication.isPaused = false;
        await Task.Delay(700);

        var director = Object.FindFirstObjectByType<RoomWaveDirector>();
        var safety = 0;
        while (director != null && !director.IsCleared && safety < 50)
        {
            safety++;
            foreach (var enemy in Object.FindObjectsByType<EnemyDeath>(FindObjectsSortMode.None))
            {
                var health = enemy.GetComponent<HealthBehaviour>();
                if (health?.Health == null || health.Health.IsDead)
                {
                    continue;
                }

                while (!health.Health.IsDead)
                {
                    health.Health.TakeDamage(null, 50f, null);
                }
            }

            await Task.Delay(350);
        }

        // Wall-clock wait; timeScale should be 0 after summary.
        await Task.Delay(400);

        var tracker = Object.FindFirstObjectByType<RunEndTrackerBehaviour>();
        var summary = Object.FindFirstObjectByType<RunSummaryScreen>(FindObjectsInactive.Include);
        var view = summary != null ? summary.GetComponent<RunSummaryView>() : null;
        var viewSo = view != null ? new UnityEditor.SerializedObject(view) : null;
        var viewRoot = viewSo?.FindProperty("root").objectReferenceValue as GameObject;
        var title = viewSo?.FindProperty("titleText").objectReferenceValue as TMPro.TextMeshProUGUI;

        sb.AppendLine($"cleared={director?.IsCleared} hasEnded={tracker?.Tracker?.HasEnded}");
        sb.AppendLine($"summaryVisible={summary?.IsVisible} viewRootActive={viewRoot != null && viewRoot.activeSelf}");
        sb.AppendLine($"title={(title != null ? title.text : "null")}");
        sb.AppendLine($"overlays={root?.Controller?.OverlayCount} timeScale={Time.timeScale}");
        sb.AppendLine($"topOverlay={(root != null && root.Controller.OverlayCount > 0 ? "yes" : "none")}");
        if (root != null)
        {
            var overlays = root.transform.Find("Overlays");
            if (overlays != null)
            {
                for (var i = 0; i < overlays.childCount; i++)
                {
                    var child = overlays.GetChild(i);
                    sb.AppendLine($"  overlays/{i}={child.name} active={child.gameObject.activeSelf}");
                }
            }
        }

        return sb.ToString();
    }
}
