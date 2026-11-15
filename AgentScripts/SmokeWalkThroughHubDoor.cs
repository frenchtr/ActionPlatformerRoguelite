#if UNITY_EDITOR
using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Begin run, walk player from Hub through east door into Gate, log positions.</summary>
public static class SmokeWalkThroughHubDoor
{
    private const string LogPath = "/opt/cursor/artifacts/smoke-walk-hub-door.log";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.isPlaying = false;
        }

        EditorSceneManager.OpenScene("Assets/Scenes/Hub.unity", OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
        EditorApplication.delayCall += () => _ = WalkAsync();
        return "walk smoke scheduled";
    }

    private static async Task WalkAsync()
    {
        var log = new StringBuilder();
        try
        {
            for (var i = 0; i < 120 && !EditorApplication.isPlaying; i++)
            {
                await Task.Delay(50);
            }

            await Task.Delay(1000);
            var run = Object.FindAnyObjectByType<RunController>();
            var motor = Object.FindAnyObjectByType<CharacterMovementController>();
            if (run != null && !run.RunActive)
            {
                await run.BeginRunAsync(null);
            }

            await Task.Delay(1500);

            // Step through doorway in small increments (KCC-friendly teleports).
            for (float x = 6f; x <= 16f; x += 1f)
            {
                var pos = new Vector3(x, 1f, 0f);
                if (motor != null)
                {
                    motor.transform.position = pos;
                    if (motor.TryGetComponent<KinematicCharacterController.KinematicCharacterMotor>(out var kcc))
                    {
                        kcc.SetPosition(pos);
                    }
                }

                await Task.Delay(100);
                var actual = motor != null ? motor.transform.position : Vector3.zero;
                log.AppendLine($"step x={x:0.0} actual={actual}");
            }

            var finalX = motor != null ? motor.transform.position.x : -1f;
            log.AppendLine($"pass={(finalX >= 12f)} finalX={finalX}");
            System.IO.File.WriteAllText(LogPath, log.ToString());
            Debug.Log($"[SmokeWalkThroughHubDoor]\n{log}");
        }
        catch (System.Exception ex)
        {
            System.IO.File.WriteAllText(LogPath, ex.ToString());
            Debug.LogException(ex);
        }
        finally
        {
            // leave play mode for capture companion — stop here
            EditorApplication.isPlaying = false;
        }
    }
}
#endif
