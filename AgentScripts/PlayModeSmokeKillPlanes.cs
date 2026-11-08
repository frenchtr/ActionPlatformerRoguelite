using System.Text;
using System.Threading.Tasks;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Arena;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering;
using UnityEngine;

public static class PlayModeSmokeKillPlanes
{
    public static async Task<string> Run()
    {
        var sb = new StringBuilder();
        var root = Object.FindFirstObjectByType<UIRoot>();
        var offering = Object.FindFirstObjectByType<OfferingScreen>(FindObjectsInactive.Include);
        if (root != null && offering != null && offering.IsVisible)
        {
            root.Controller.PopOverlay(offering);
        }

        Time.timeScale = 1f;
        UnityEditor.EditorApplication.isPaused = false;
        await Task.Delay(300);

        var planes = Object.FindObjectsByType<KillPlane>(FindObjectsSortMode.None);
        sb.AppendLine($"killPlanes={planes.Length}");

        // Drop an enemy into the bottom kill volume.
        await Task.Delay(900);
        var enemy = Object.FindFirstObjectByType<EnemyPatrolBrain>();
        var enemyHealth = enemy != null ? enemy.GetComponent<HealthBehaviour>() : null;
        if (enemy != null)
        {
            var motor = enemy.GetComponent<KinematicCharacterMotor>();
            motor.SetPosition(new Vector3(0f, -6f, 0f));
        }

        await Task.Delay(400);
        sb.AppendLine($"enemyDroppedDead={enemyHealth == null || enemyHealth.Health == null || enemyHealth.Health.IsDead}");

        // Fresh play session already may have ended from enemy death only — check player drop on a clean note:
        var player = Object.FindFirstObjectByType<CharacterMovementController>();
        var playerHealth = player != null ? player.GetComponent<HealthBehaviour>() : null;
        var tracker = Object.FindFirstObjectByType<RunEndTrackerBehaviour>();
        if (player != null && playerHealth?.Health != null && !playerHealth.Health.IsDead)
        {
            var motor = player.GetComponent<KinematicCharacterMotor>();
            motor.SetPosition(new Vector3(0f, -6f, 0f));
            await Task.Delay(400);
            sb.AppendLine($"playerDroppedDead={playerHealth.Health.IsDead}");
            sb.AppendLine($"runEnded={tracker?.Tracker?.HasEnded}");
        }
        else
        {
            sb.AppendLine("playerAlreadyDeadOrMissing=True");
        }

        return sb.ToString();
    }
}
