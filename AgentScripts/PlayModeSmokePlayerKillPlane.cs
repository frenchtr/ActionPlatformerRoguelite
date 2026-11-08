using System.Text;
using System.Threading.Tasks;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.RunSummary;
using UnityEngine;

public static class PlayModeSmokePlayerKillPlane
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        var root = Object.FindFirstObjectByType<UIRoot>();
        var offering = Object.FindFirstObjectByType<OfferingScreen>(FindObjectsInactive.Include);
        if (root != null && offering != null && offering.IsVisible) root.Controller.PopOverlay(offering);
        Time.timeScale = 1f;
        UnityEditor.EditorApplication.isPaused = false;

        // Freeze/despawn enemies so they cannot kill the player first.
        foreach (var e in Object.FindObjectsByType<TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy.EnemyPatrolBrain>(FindObjectsSortMode.None))
        {
            Object.Destroy(e.gameObject);
        }

        await Task.Delay(200);
        var player = Object.FindFirstObjectByType<CharacterMovementController>();
        var health = player.GetComponent<HealthBehaviour>();
        var tracker = Object.FindFirstObjectByType<RunEndTrackerBehaviour>();
        var killable = player.GetComponent<KillableBehaviour>();
        sb.AppendLine($"before hp={health.Health.Current.Value} dead={health.Health.IsDead} killable={(killable != null)} hasEnded={tracker.Tracker.HasEnded}");

        player.GetComponent<KinematicCharacterMotor>().SetPosition(new Vector3(0f, -6f, 0f));
        await Task.Delay(500);

        var summary = Object.FindFirstObjectByType<RunSummaryScreen>(FindObjectsInactive.Include);
        sb.AppendLine($"after hp={health.Health.Current.Value} dead={health.Health.IsDead} hasEnded={tracker.Tracker.HasEnded}");
        sb.AppendLine($"summaryVisible={summary != null && summary.IsVisible} timeScale={Time.timeScale} pos={player.transform.position}");
        return sb.ToString();
    }
}
