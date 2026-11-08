using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEngine;

public static class InspectRunEndTracker
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var trackerBeh = Object.FindFirstObjectByType<RunEndTrackerBehaviour>();
        var so = new SerializedObject(trackerBeh);
        var playerField = so.FindProperty("player").objectReferenceValue as HealthBehaviour;
        sb.AppendLine($"trackerPlayer={(playerField != null ? playerField.name : "null")} id={(playerField != null ? playerField.GetInstanceID() : 0)}");
        sb.AppendLine($"hasEnded={trackerBeh.Tracker.HasEnded} kills={trackerBeh.Tracker.Kills}");

        foreach (var h in Object.FindObjectsByType<HealthBehaviour>(FindObjectsSortMode.None))
        {
            var pc = h.GetComponent<CharacterMovementController>() != null;
            var en = h.GetComponent<EnemyPatrolBrain>() != null;
            sb.AppendLine(
                $"health={h.name} id={h.GetInstanceID()} dead={h.Health != null && h.Health.IsDead} pc={pc} enemy={en} same={ReferenceEquals(h, playerField)}");
        }

        return sb.ToString();
    }
}
