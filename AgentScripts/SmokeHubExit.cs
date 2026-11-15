#if UNITY_EDITOR
using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Play-mode smoke: Hub exit trigger starts the chain and snaps Gate to the east door.
/// </summary>
public static class SmokeHubExit
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.isPlaying = false;
        }

        EditorSceneManager.OpenScene("Assets/Scenes/Hub.unity", OpenSceneMode.Single);
        EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity", OpenSceneMode.Additive);
        EditorApplication.isPlaying = true;

        // Entry continues after domain reload via delayCall chain from an editor update waiter.
        EditorApplication.delayCall += () => _ = WaitAndProbeAsync();
        return "entered play mode; probe scheduled";
    }

    private static async Task WaitAndProbeAsync()
    {
        var log = new StringBuilder();
        try
        {
            for (var i = 0; i < 120 && !EditorApplication.isPlaying; i++)
            {
                await Task.Delay(50);
            }

            await Task.Delay(500);

            var motor = Object.FindAnyObjectByType<CharacterMovementController>();
            var run = Object.FindAnyObjectByType<RunController>();
            log.AppendLine($"player={(motor != null)} run={(run != null)} runActive={(run != null && run.RunActive)}");

            if (motor != null)
            {
                motor.transform.position = new Vector3(8f, 1f, 0f);
                if (motor.TryGetComponent<KinematicCharacterController.KinematicCharacterMotor>(out var kcc))
                {
                    kcc.SetPosition(new Vector3(8f, 1f, 0f));
                }
            }

            await Task.Delay(1500);

            run = Object.FindAnyObjectByType<RunController>();
            log.AppendLine($"afterTeleport runActive={(run != null && run.RunActive)} index={(run != null ? run.CurrentChainIndex : -1)}");

            LevelModule gateModule = null;
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                log.AppendLine($"scene[{i}]={scene.name} loaded={scene.isLoaded}");
                if (!scene.isLoaded || scene.name != "Gate")
                {
                    continue;
                }

                foreach (var root in scene.GetRootGameObjects())
                {
                    gateModule = root.GetComponentInChildren<LevelModule>(true);
                    if (gateModule != null)
                    {
                        break;
                    }
                }
            }

            if (gateModule != null)
            {
                var prev = gateModule.PreviousCoupler != null ? gateModule.PreviousCoupler.Position : Vector3.zero;
                log.AppendLine($"gateModulePos={gateModule.transform.position} previousCoupler={prev}");
                log.AppendLine($"doorAligned={(Mathf.Abs(prev.x - 9.5f) < 0.25f)}");
            }
            else
            {
                log.AppendLine("gateModule=null");
            }

            System.IO.File.WriteAllText("/opt/cursor/artifacts/smoke-hub-exit.log", log.ToString());
            Debug.Log($"[SmokeHubExit]\n{log}");
        }
        catch (System.Exception ex)
        {
            System.IO.File.WriteAllText("/opt/cursor/artifacts/smoke-hub-exit.log", ex.ToString());
            Debug.LogException(ex);
        }
        finally
        {
            EditorApplication.isPlaying = false;
        }
    }
}
#endif
