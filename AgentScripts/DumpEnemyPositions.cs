using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering;
using Unity.Cinemachine;
using UnityEngine;

public static class DumpEnemyPositions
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

        var player = Object.FindFirstObjectByType<CharacterMovementController>();
        var vcam = Object.FindFirstObjectByType<CinemachineCamera>();
        sb.AppendLine($"vcam={(vcam != null)} follow={(vcam != null && vcam.Target.TrackingTarget != null ? vcam.Target.TrackingTarget.name : "null")}");

        // Park player at arena center so viewport test matches fight framing.
        if (player != null)
        {
            var motor = player.GetComponent<KinematicCharacterController.KinematicCharacterMotor>();
            if (motor != null)
            {
                motor.SetPosition(new Vector3(0f, 0f, 0f));
            }
            else
            {
                player.transform.position = new Vector3(0f, 0f, 0f);
            }
        }

        await Task.Delay(1500);

        var cam = Camera.main;
        var director = Object.FindFirstObjectByType<RoomWaveDirector>();
        sb.AppendLine($"player={(player != null ? player.transform.position.ToString("F2") : "null")}");
        sb.AppendLine($"cam={(cam != null ? cam.transform.position.ToString("F2") : "null")}");
        sb.AppendLine($"wave={director?.WaveIndex} alive={director?.AliveCount}");

        var enemies = Object.FindObjectsByType<EnemyPatrolBrain>(FindObjectsSortMode.None);
        var inViewCount = 0;
        sb.AppendLine($"enemyCount={enemies.Length}");
        foreach (var e in enemies)
        {
            var p = e.transform.position;
            var vp = cam != null ? cam.WorldToViewportPoint(p) : Vector3.zero;
            var inView = vp.z > 0 && vp.x >= 0f && vp.x <= 1f && vp.y >= 0f && vp.y <= 1f;
            if (inView) inViewCount++;
            sb.AppendLine($"  {e.name} pos={p.ToString("F2")} viewport={vp.ToString("F2")} inView={inView}");
        }
        sb.AppendLine($"inViewCount={inViewCount}/{enemies.Length}");
        return sb.ToString();
    }
}
