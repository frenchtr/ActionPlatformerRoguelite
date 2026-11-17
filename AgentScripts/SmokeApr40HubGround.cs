#if UNITY_EDITOR
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Hub boot smoke: enter Play, wait for preload, confirm chain stays at Hub index 0
/// with floor under the real player (PlayerCharacterInput), not an enemy CMC.
/// </summary>
public static class SmokeApr40HubGround
{
    private const string LogPath = "/opt/cursor/artifacts/smoke-apr40-hub-ground.log";

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.isPlaying = false;
        }

        EditorSceneManager.OpenScene("Assets/Scenes/Hub.unity", OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
        EditorApplication.delayCall += () => _ = WaitAndProbeAsync();
        return "hub ground probe scheduled";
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

            // Let RunController Start/preload settle (Gate + TeachingHorde enemies load).
            await Task.Delay(3500);

            var run = Object.FindAnyObjectByType<RunController>();
            var playerInput = Object.FindAnyObjectByType<PlayerCharacterInput>();
            var anyMotor = Object.FindAnyObjectByType<CharacterMovementController>();
            var allMotors = Object.FindObjectsByType<CharacterMovementController>();
            var playerTag = GameObject.FindGameObjectWithTag("Player");

            log.AppendLine(
                $"run={(run != null)} playerInput={(playerInput != null)} " +
                $"anyMotor={(anyMotor != null)} motorCount={allMotors.Length} playerTag={(playerTag != null)}");

            if (run != null)
            {
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var t = typeof(RunController);
                var wiredTarget = (int)t.GetField("wiredAdvanceTargetIndex", flags).GetValue(run);
                var playerRoot = t.GetField("playerRoot", flags).GetValue(run) as Transform;
                log.AppendLine(
                    $"index={run.CurrentChainIndex} active={run.RunActive} wiredTarget={wiredTarget} " +
                    $"loaded={run.RoomLoader?.LoadedCount} west={run.RoomLoader?.HasHubWestPlug} east={run.RoomLoader?.HasHubEastPlug} " +
                    $"playerRoot={(playerRoot != null ? playerRoot.position.ToString() : "null")} " +
                    $"playerRootIsInput={(playerRoot != null && playerRoot.GetComponent<PlayerCharacterInput>() != null)}");

                DumpModules(log, run);
            }

            for (var i = 0; i < allMotors.Length; i++)
            {
                var m = allMotors[i];
                if (m == null)
                {
                    continue;
                }

                var isPlayer = m.GetComponent<PlayerCharacterInput>() != null;
                log.AppendLine(
                    $"motor[{i}] name={m.name} pos={m.transform.position} isPlayerInput={isPlayer}");
            }

            if (playerInput != null)
            {
                var pos = playerInput.transform.position;
                var grounded = Physics.Raycast(pos + Vector3.up * 0.5f, Vector3.down, out var hit, 5f);
                log.AppendLine(
                    $"playerPos={pos} grounded={grounded} hit={(grounded ? hit.collider.name + "@" + hit.point : "none")} " +
                    $"hitDist={(grounded ? hit.distance.ToString("F2") : "n/a")}");

                for (var dx = -2; dx <= 2; dx++)
                {
                    var origin = pos + new Vector3(dx, 2f, 0f);
                    var hasFloor = Physics.Raycast(origin, Vector3.down, out var floorHit, 10f);
                    log.AppendLine(
                        $"floorSample dx={dx} hit={hasFloor} " +
                        $"{(hasFloor ? floorHit.collider.name + " y=" + floorHit.point.y.ToString("F2") : "VOID")}");
                }
            }

            if (playerTag != null && playerInput != null)
            {
                log.AppendLine(
                    $"tagPos={playerTag.transform.position} playerPos={playerInput.transform.position} " +
                    $"same={(playerTag.transform == playerInput.transform)} " +
                    $"dist={Vector3.Distance(playerTag.transform.position, playerInput.transform.position):F2}");
            }

            var ok = run != null
                     && playerInput != null
                     && run.CurrentChainIndex == 0
                     && !run.RunActive
                     && Physics.Raycast(playerInput.transform.position + Vector3.up * 0.5f, Vector3.down, 5f);
            log.AppendLine($"RESULT={(ok ? "PASS" : "FAIL")}");
        }
        catch (System.Exception ex)
        {
            log.AppendLine("EXCEPTION " + ex);
        }
        finally
        {
            System.IO.File.WriteAllText(LogPath, log.ToString());
            Debug.Log("[SmokeApr40HubGround]\n" + log);
            EditorApplication.isPlaying = false;
        }
    }

    private static void DumpModules(StringBuilder log, RunController run)
    {
        if (run?.RoomLoader == null)
        {
            return;
        }

        for (var i = 0; i < 8; i++)
        {
            if (!run.RoomLoader.TryGet(i, out var module) || module == null)
            {
                continue;
            }

            var prev = module.PreviousCoupler != null ? module.PreviousCoupler.Position.x.ToString("F1") : "null";
            var next = module.NextCoupler != null ? module.NextCoupler.Position.x.ToString("F1") : "null";
            log.AppendLine(
                $"module[{i}] {module.gameObject.scene.name} pos={module.transform.position} prevX={prev} nextX={next}");
        }
    }
}
#endif
