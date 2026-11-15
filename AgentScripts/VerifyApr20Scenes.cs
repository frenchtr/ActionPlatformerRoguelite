using System.Linq;
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Hub;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class VerifyApr20Scenes
{
    public static string Run()
    {
        var log = new StringBuilder();
        var build = string.Join("\n", EditorBuildSettings.scenes.Select(s => $"{s.enabled}:{s.path}"));
        log.AppendLine("BUILD:");
        log.AppendLine(build);

        var gameplay = EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity", OpenSceneMode.Single);
        var rc = Object.FindAnyObjectByType<RunController>();
        var tracker = Object.FindAnyObjectByType<RunEndTrackerBehaviour>();
        var player = GameObject.Find("PlayerCharacter");
        log.AppendLine($"Gameplay RunController={rc != null} Tracker={tracker != null} Player={player != null}");

        var hub = EditorSceneManager.OpenScene("Assets/Scenes/Hub.unity", OpenSceneMode.Single);
        var module = Object.FindAnyObjectByType<LevelModule>();
        var begin = Object.FindAnyObjectByType<BeginRunInteractable>();
        var playerInHub = GameObject.Find("PlayerCharacter");
        log.AppendLine($"Hub LevelModule={module != null} Begin={begin != null} PlayerAbsent={playerInHub == null}");

        EditorSceneManager.OpenScene("Assets/Scenes/Gameplay/Rooms/Gate.unity", OpenSceneMode.Single);
        log.AppendLine($"Gate Gate={Object.FindAnyObjectByType<Gate>() != null} LevelModule={Object.FindAnyObjectByType<LevelModule>() != null}");

        EditorSceneManager.OpenScene("Assets/Scenes/Gameplay/Rooms/Horde_01.unity", OpenSceneMode.Single);
        log.AppendLine($"Horde_01 Room={Object.FindAnyObjectByType<Room>() != null} LevelModule={Object.FindAnyObjectByType<LevelModule>() != null}");

        EditorSceneManager.OpenScene("Assets/Scenes/Gameplay/Rooms/Boss.unity", OpenSceneMode.Single);
        log.AppendLine($"Boss Room={Object.FindAnyObjectByType<Room>() != null} BossMarker={Object.FindAnyObjectByType<BossMarker>() != null}");

        var chain = AssetDatabase.LoadAssetAtPath<EncounterChainDefinition>("Assets/Runtime/Run/Apr20 Encounter Chain.asset");
        log.AppendLine($"Chain count={chain?.Count}");
        return log.ToString().TrimEnd();
    }
}
