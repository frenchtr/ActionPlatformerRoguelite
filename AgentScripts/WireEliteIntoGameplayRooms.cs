#if UNITY_EDITOR
using System.IO;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

/// <summary>
/// Wires APR-16 elite encounter into the APR-20 Gameplay room chain:
/// EliteClearFlow on Gameplay shell + EliteEncounterDirector in Elite.unity.
/// </summary>
public static class WireEliteIntoGameplayRooms
{
    private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";
    private const string EliteScenePath = "Assets/Scenes/Gameplay/Rooms/Elite.unity";
    private const string TablePath = "Assets/Runtime/Room/SpawnTable.asset";
    private const string SlashPath = "Assets/Runtime/Room/Formations/Formation_Melee.asset";
    private const string EliteFormationPath = "Assets/Runtime/Room/Formations/Formation_Elite.asset";
    private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";

    [MenuItem("APR/Wire Elite Into Gameplay Rooms")]
    public static void Run()
    {
        WireGameplayShell();
        WireEliteRoom();
        AssetDatabase.SaveAssets();
        Debug.Log("[WireEliteIntoGameplayRooms] Done.");
    }

    private static void WireGameplayShell()
    {
        var scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
        EliteClearFlowBehaviour existing = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            existing = root.GetComponentInChildren<EliteClearFlowBehaviour>(true);
            if (existing != null)
            {
                break;
            }
        }

        if (existing == null)
        {
            var go = new GameObject("EliteClearFlow");
            existing = go.AddComponent<EliteClearFlowBehaviour>();
            SceneManager.MoveGameObjectToScene(go, scene);
        }

        var so = new SerializedObject(existing);
        so.FindProperty("signalBus").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
        so.FindProperty("runEndTracker").objectReferenceValue =
            Object.FindAnyObjectByType<RunEndTrackerBehaviour>();
        so.FindProperty("uiRoot").objectReferenceValue =
            Object.FindAnyObjectByType<UIRoot>();
        so.FindProperty("roomId").stringValue = EliteEncounterDirector.DefaultRoomId;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[WireEliteIntoGameplayRooms] Gameplay EliteClearFlow wired.");
    }

    private static void WireEliteRoom()
    {
        var scene = EditorSceneManager.OpenScene(EliteScenePath, OpenSceneMode.Single);
        var room = Object.FindAnyObjectByType<RoomModule>();
        if (room == null)
        {
            throw new System.InvalidOperationException("Elite.unity has no Room component.");
        }

        EliteEncounterDirector director = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            director = root.GetComponentInChildren<EliteEncounterDirector>(true);
            if (director != null)
            {
                break;
            }
        }

        Transform encounterRoot;
        if (director == null)
        {
            var go = new GameObject("EliteEncounter");
            SceneManager.MoveGameObjectToScene(go, scene);
            encounterRoot = go.transform;
            director = go.AddComponent<EliteEncounterDirector>();
        }
        else
        {
            encounterRoot = director.transform;
        }

        // Scene-level prefab override under Room so spawn points move with LevelModuleAlign.
        if (encounterRoot.parent != room.transform)
        {
            encounterRoot.SetParent(room.transform, worldPositionStays: false);
        }

        var eliteSpawn = EnsureChild(encounterRoot, "EliteSpawn", new Vector3(0f, 0f, 0f));
        var escort0 = EnsureChild(encounterRoot, "EscortSpawn_0", new Vector3(-4f, 0f, 0f));
        var escort1 = EnsureChild(encounterRoot, "EscortSpawn_1", new Vector3(4f, 0f, 0f));
        // Two extra points so the 60% cap can place the elite plus two escorts.
        var spare0 = EnsureChild(encounterRoot, "SpareSpawn_0", new Vector3(-2f, 0f, 0f));
        var spare1 = EnsureChild(encounterRoot, "SpareSpawn_1", new Vector3(2f, 0f, 0f));

        var so = new SerializedObject(director);
        so.FindProperty("room").objectReferenceValue = room;
        so.FindProperty("spawnTable").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<SpawnTable>(TablePath);
        var formations = so.FindProperty("formations");
        formations.arraySize = 2;
        formations.GetArrayElementAtIndex(0).objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<Formation>(EliteFormationPath);
        formations.GetArrayElementAtIndex(1).objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<Formation>(SlashPath);
        so.FindProperty("maximumBudget").intValue = 0;
        so.FindProperty("signalBus").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
        so.FindProperty("startOnEnable").boolValue = false;
        so.FindProperty("beginOnRoomEnter").boolValue = true;
        so.FindProperty("telegraphSeconds").floatValue = SpawnTelegraphTiming.WarningSeconds;

        var pointsProp = so.FindProperty("spawnPoints");
        pointsProp.arraySize = 5;
        pointsProp.GetArrayElementAtIndex(0).objectReferenceValue = eliteSpawn;
        pointsProp.GetArrayElementAtIndex(1).objectReferenceValue = escort0;
        pointsProp.GetArrayElementAtIndex(2).objectReferenceValue = escort1;
        pointsProp.GetArrayElementAtIndex(3).objectReferenceValue = spare0;
        pointsProp.GetArrayElementAtIndex(4).objectReferenceValue = spare1;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[WireEliteIntoGameplayRooms] Elite.unity director wired.");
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
}
#endif
