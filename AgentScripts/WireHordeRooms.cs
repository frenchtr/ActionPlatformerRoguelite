#if UNITY_EDITOR
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

/// <summary>
/// Wires RoomWaveDirector into APR-20 Horde gameplay rooms (Elite enter-gate pattern).
/// unity command script run --file AgentScripts/WireHordeRooms.cs --entry WireHordeRooms.Run
/// </summary>
public static class WireHordeRooms
{
    private const string RoomsDir = "Assets/Scenes/Gameplay/Rooms";
    private const string EnemyPrefabPath = "Assets/Runtime/Enemy/PatrolSlashEnemy.prefab";
    private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";

    private static readonly string[] HordeScenes =
    {
        "Combat_01",
        "Combat_02",
        "Combat_03",
        "Combat_04",
        "Combat_05",
    };

    // East half of the arena, facing west toward the entrance. WaveSpawnLayout
    // spreads across this band — keep it clear of room-center player enter.
    private static readonly Vector3[] SpawnLocalPositions =
    {
        new(2f, 0f, 0f),
        new(5f, 0f, 0f),
        new(8f, 0f, 0f),
        new(11f, 0f, 0f),
    };

    [MenuItem("APR/Wire Horde Rooms")]
    public static string Run()
    {
        var log = new StringBuilder();
        // Load as Object so ephemeral script-run assemblies can assign the project SO reference.
        var signalBus = AssetDatabase.LoadMainAssetAtPath(SignalBusPath);
        var enemy = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);

        if (signalBus == null)
        {
            throw new System.InvalidOperationException($"Missing signal bus at {SignalBusPath}");
        }

        if (enemy == null)
        {
            throw new System.InvalidOperationException($"Missing enemy prefab at {EnemyPrefabPath}");
        }

        for (var i = 0; i < HordeScenes.Length; i++)
        {
            var sceneName = HordeScenes[i];
            var path = $"{RoomsDir}/{sceneName}.unity";
            WireScene(path, sceneName, signalBus, enemy, log);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[WireHordeRooms] Done.\n{log}");
        return log.ToString().TrimEnd();
    }

    private static void WireScene(
        string scenePath,
        string roomId,
        Object signalBus,
        GameObject enemy,
        StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var room = Object.FindAnyObjectByType<RoomModule>();
        if (room == null)
        {
            throw new System.InvalidOperationException($"{scenePath} has no Room component.");
        }

        RoomWaveDirector director = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            director = root.GetComponentInChildren<RoomWaveDirector>(true);
            if (director != null)
            {
                break;
            }
        }

        Transform encounterRoot;
        if (director == null)
        {
            var directorGo = new GameObject("RoomWaveDirector");
            SceneManager.MoveGameObjectToScene(directorGo, scene);
            encounterRoot = directorGo.transform;
            director = directorGo.AddComponent<RoomWaveDirector>();
        }
        else
        {
            encounterRoot = director.transform;
        }

        // Scene-level override under Room so spawn points move with LevelModuleAlign.
        if (encounterRoot.parent != room.transform)
        {
            encounterRoot.SetParent(room.transform, worldPositionStays: false);
        }

        encounterRoot.localPosition = Vector3.zero;
        encounterRoot.localRotation = Quaternion.identity;

        var spawnRoot = EnsureChild(encounterRoot, "WaveSpawnPoints", Vector3.zero);
        for (var i = spawnRoot.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(spawnRoot.GetChild(i).gameObject);
        }

        var spawnPoints = new Transform[SpawnLocalPositions.Length];
        for (var i = 0; i < SpawnLocalPositions.Length; i++)
        {
            var point = new GameObject($"Spawn_{i}");
            point.transform.SetParent(spawnRoot, false);
            point.transform.localPosition = SpawnLocalPositions[i];
            // Face west toward the player entrance (previous coupler).
            point.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            spawnPoints[i] = point.transform;
        }

        var so = new SerializedObject(director);
        so.FindProperty("roomId").stringValue = roomId;
        so.FindProperty("room").objectReferenceValue = room;
        so.FindProperty("enemyPrefab").objectReferenceValue = enemy;
        so.FindProperty("signalBus").objectReferenceValue = signalBus;
        so.FindProperty("startOnEnable").boolValue = false;
        so.FindProperty("beginOnRoomEnter").boolValue = true;
        so.FindProperty("endlessMode").boolValue = false;

        var spawnProp = so.FindProperty("spawnPoints");
        spawnProp.arraySize = spawnPoints.Length;
        for (var i = 0; i < spawnPoints.Length; i++)
        {
            spawnProp.GetArrayElementAtIndex(i).objectReferenceValue = spawnPoints[i];
        }

        var wavesProp = so.FindProperty("waves");
        wavesProp.arraySize = 3;
        SetWave(wavesProp.GetArrayElementAtIndex(0), 3, 0.5f);
        SetWave(wavesProp.GetArrayElementAtIndex(1), 5, 1f);
        SetWave(wavesProp.GetArrayElementAtIndex(2), 7, 1.25f);
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine($"{scenePath} roomId={roomId} spawns={spawnPoints.Length} beginOnRoomEnter=true");
    }

    private static Transform EnsureChild(Transform parent, string name, Vector3 localPosition)
    {
        var existing = parent.Find(name);
        if (existing != null)
        {
            existing.localPosition = localPosition;
            return existing;
        }

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        return go.transform;
    }

    private static void SetWave(SerializedProperty wave, int count, float delay)
    {
        wave.FindPropertyRelative("Count").intValue = count;
        wave.FindPropertyRelative("DelayBeforeSpawn").floatValue = delay;
    }
}
#endif
