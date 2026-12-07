using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// APR-11: kitbash TeachingHorde Gameplay room with one finite teaching wave,
/// inserted after the first Gate in the APR-20 encounter chain.
/// unity command script run --file AgentScripts/BuildTeachingHorde.cs --entry BuildTeachingHorde.Build
/// </summary>
public static class BuildTeachingHorde
{
    private const string RoomsDir = "Assets/Scenes/Gameplay/Rooms";
    private const string TeachingScenePath = RoomsDir + "/TeachingHorde.unity";
    private const string RoomPrefabPath = "Assets/Runtime/Kitbash/Rooms/Room_60x20x22.prefab";
    private const string EnemyPrefabPath = "Assets/Runtime/Enemy/PatrolSlashEnemy.prefab";
    private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";
    private const string ChainPath = "Assets/Runtime/Run/Apr20 Encounter Chain.asset";
    private const string HubScenePath = "Assets/Scenes/Hub.unity";
    private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";

    public static string Build()
    {
        var log = new StringBuilder();
        var signalBus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
        var enemy = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
        var roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RoomPrefabPath);

        if (signalBus == null)
        {
            throw new System.InvalidOperationException($"Missing signal bus at {SignalBusPath}");
        }

        if (enemy == null)
        {
            throw new System.InvalidOperationException($"Missing enemy prefab at {EnemyPrefabPath}");
        }

        if (roomPrefab == null)
        {
            throw new System.InvalidOperationException($"Missing room prefab at {RoomPrefabPath}");
        }

        BuildTeachingRoom(roomPrefab, signalBus, enemy, log);
        UpdateEncounterChain(log);
        UpdateBuildSettings(log);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return log.ToString().TrimEnd();
    }

    private static void BuildTeachingRoom(
        GameObject roomPrefab,
        ScriptableSignalBus signalBus,
        GameObject enemy,
        StringBuilder log)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = TeachingWaveConfig.SceneName;

        var root = (GameObject)PrefabUtility.InstantiatePrefab(roomPrefab, scene);
        root.name = TeachingWaveConfig.SceneName;
        root.transform.position = Vector3.zero;

        var room = root.GetComponent<Room>() ?? root.GetComponentInChildren<Room>();
        if (room == null)
        {
            throw new System.InvalidOperationException("Room prefab is missing Room component.");
        }

        room.Configure(RoomType.Horde, TeachingWaveConfig.RoomId);
        var roomSo = new SerializedObject(room);
        roomSo.FindProperty("roomType").enumValueIndex = (int)RoomType.Horde;
        roomSo.FindProperty("roomId").stringValue = TeachingWaveConfig.RoomId;
        roomSo.ApplyModifiedPropertiesWithoutUndo();

        var spawnRoot = new GameObject("WaveSpawnPoints");
        spawnRoot.transform.SetParent(root.transform, false);
        spawnRoot.transform.localPosition = Vector3.zero;

        var spawnPoints = new Transform[3];
        for (var i = 0; i < spawnPoints.Length; i++)
        {
            var point = new GameObject($"Spawn_{i}");
            point.transform.SetParent(spawnRoot.transform, false);
            // Even spacing across the play plane, facing west (toward player entrance).
            point.transform.localPosition = new Vector3(2f + i * 3f, 0f, 0f);
            point.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            spawnPoints[i] = point.transform;
        }

        var directorGo = new GameObject("RoomWaveDirector");
        directorGo.transform.SetParent(root.transform, false);
        var director = directorGo.AddComponent<RoomWaveDirector>();
        var directorSo = new SerializedObject(director);
        directorSo.FindProperty("roomId").stringValue = TeachingWaveConfig.RoomId;
        directorSo.FindProperty("enemyPrefab").objectReferenceValue = enemy;
        directorSo.FindProperty("signalBus").objectReferenceValue = signalBus;
        // Stay dormant on prefetch until the preceding Gate unlocks inhabitants.
        directorSo.FindProperty("startOnEnable").boolValue = false;
        directorSo.FindProperty("beginOnRoomEnter").boolValue = true;
        directorSo.FindProperty("endlessMode").boolValue = false;

        var spawnProp = directorSo.FindProperty("spawnPoints");
        spawnProp.arraySize = spawnPoints.Length;
        for (var i = 0; i < spawnPoints.Length; i++)
        {
            spawnProp.GetArrayElementAtIndex(i).objectReferenceValue = spawnPoints[i];
        }

        var waves = TeachingWaveConfig.CreateDefaultWaves();
        var wavesProp = directorSo.FindProperty("waves");
        wavesProp.arraySize = waves.Length;
        for (var i = 0; i < waves.Length; i++)
        {
            var element = wavesProp.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("Count").intValue = waves[i].Count;
            element.FindPropertyRelative("DelayBeforeSpawn").floatValue = waves[i].DelayBeforeSpawn;
        }

        directorSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, TeachingScenePath);
        log.AppendLine(TeachingScenePath);
    }

    private static void UpdateEncounterChain(StringBuilder log)
    {
        var chain = AssetDatabase.LoadAssetAtPath<EncounterChainDefinition>(ChainPath);
        if (chain == null)
        {
            throw new System.InvalidOperationException($"Missing encounter chain at {ChainPath}");
        }

        chain.SetEntries(new[]
        {
            new EncounterChainEntry("Hub", RoomType.Home),
            new EncounterChainEntry("Gate", RoomType.Gate),
            new EncounterChainEntry(TeachingWaveConfig.SceneName, RoomType.Horde),
            new EncounterChainEntry("Gate", RoomType.Gate),
            new EncounterChainEntry("Combat_01", RoomType.Horde),
            new EncounterChainEntry("Gate", RoomType.Gate),
            new EncounterChainEntry("Combat_02", RoomType.Horde),
            new EncounterChainEntry("Gate", RoomType.Gate),
            new EncounterChainEntry("Elite", RoomType.Elite),
            new EncounterChainEntry("Gate", RoomType.Gate),
            new EncounterChainEntry("Shop", RoomType.Shop),
            new EncounterChainEntry("Gate", RoomType.Gate),
            new EncounterChainEntry("Combat_03", RoomType.Horde),
            new EncounterChainEntry("Gate", RoomType.Gate),
            new EncounterChainEntry("Combat_04", RoomType.Horde),
            new EncounterChainEntry("Gate", RoomType.Gate),
            new EncounterChainEntry("Combat_05", RoomType.Horde),
            new EncounterChainEntry("Gate", RoomType.Gate),
            new EncounterChainEntry("Boss", RoomType.Boss),
            new EncounterChainEntry("Gate", RoomType.Gate),
            new EncounterChainEntry("Hub", RoomType.Home),
        });

        EditorUtility.SetDirty(chain);
        log.AppendLine($"{ChainPath} entries={chain.Count}");
    }

    private static void UpdateBuildSettings(StringBuilder log)
    {
        var scenePaths = new[]
        {
            HubScenePath,
            GameplayScenePath,
            $"{RoomsDir}/Gate.unity",
            TeachingScenePath,
            $"{RoomsDir}/Combat_01.unity",
            $"{RoomsDir}/Combat_02.unity",
            $"{RoomsDir}/Elite.unity",
            $"{RoomsDir}/Shop.unity",
            $"{RoomsDir}/Combat_03.unity",
            $"{RoomsDir}/Combat_04.unity",
            $"{RoomsDir}/Combat_05.unity",
            $"{RoomsDir}/Boss.unity",
        };

        EditorBuildSettings.scenes = System.Array.ConvertAll(
            scenePaths,
            path => new EditorBuildSettingsScene(path, true));

        log.AppendLine("ProjectSettings/EditorBuildSettings.asset");
    }
}
