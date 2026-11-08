using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DiagnoseExitTriggerFire
{
    public static async Task<string> Run()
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

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            player = Object.FindFirstObjectByType<TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter.CharacterMovementController>()
                ?.gameObject;
        }

        var gap = run?.ActiveRoom;
        var trigger = gap != null ? gap.GetComponentInChildren<RoomExitTrigger>() : null;
        sb.AppendLine($"room={gap?.RoomType} state={gap?.State}");
        sb.AppendLine($"player={(player != null ? player.name : "null")} tag={(player != null ? player.tag : "-")} rb={(player != null && player.GetComponent<Rigidbody>() != null)} kinematic={(player != null && player.GetComponent<Rigidbody>() != null && player.GetComponent<Rigidbody>().isKinematic)}");

        if (trigger != null)
        {
            var so = new SerializedObject(trigger);
            sb.AppendLine($"triggerArmed field via so wasArmed not serialized — pos={trigger.transform.position} enabled={trigger.enabled}");
            var box = trigger.GetComponent<BoxCollider>();
            sb.AppendLine($"box isTrigger={box.isTrigger} size={box.size}");
        }

        if (player == null || trigger == null)
        {
            return sb.ToString();
        }

        // Use motor SetPosition if available so KCC doesn't snap back.
        var motor = player.GetComponent<KinematicCharacterController.KinematicCharacterMotor>();
        var target = trigger.transform.position;
        if (motor != null)
        {
            motor.SetPosition(target);
        }
        else
        {
            player.transform.position = target;
        }

        Physics.SyncTransforms();
        sb.AppendLine($"placedAt={player.transform.position}");

        for (var i = 0; i < 40; i++)
        {
            await Task.Delay(50);
            if (!ReferenceEquals(run.ActiveRoom, gap))
            {
                sb.AppendLine($"advancedAtStep={i} to={run.ActiveRoom?.RoomType}");
                return sb.ToString();
            }
        }

        // Manual overlap probe for comparison.
        var hits = Physics.OverlapBox(
            trigger.transform.position,
            trigger.GetComponent<BoxCollider>().size * 0.5f,
            trigger.transform.rotation,
            ~0,
            QueryTriggerInteraction.Collide);
        sb.AppendLine($"manualOverlapCount={hits.Length}");
        foreach (var h in hits)
        {
            sb.AppendLine($"  hit={h.name} tag={h.tag} rb={h.attachedRigidbody != null}");
        }

        sb.AppendLine($"stillGap={ReferenceEquals(run.ActiveRoom, gap)}");
        return sb.ToString();
    }
}
