using System.Linq;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Creates GapStub and prepends it to the APR-20 encounter chain.
/// unity command script run --file AgentScripts/AddGapRoom.cs --entry AddGapRoom.Build
/// </summary>
public static class AddGapRoom
{
    private const string GapScenePath = "Assets/Scenes/Run/Rooms/GapStub.unity";
    private const string ChainAssetPath = "Assets/Runtime/Run/Apr20 Encounter Chain.asset";
    private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";

    public static string Build()
    {
        var signalBus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
        BuildGapScene(GapScenePath, signalBus);
        UpdateChainAsset();
        EnsureInBuildSettings(GapScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return GapScenePath;
    }

    private static void BuildGapScene(string path, ScriptableSignalBus signalBus)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var roomRoot = new GameObject("Room_Gap");
        var controller = roomRoot.AddComponent<RoomController>();

        // Longer corridor so the next combat room stays off-camera until the player advances.
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(roomRoot.transform, false);
        floor.transform.position = new Vector3(18f, -0.5f, 0f);
        floor.transform.localScale = new Vector3(40f, 1f, 8f);

        var entrance = new GameObject("EntranceAnchor");
        entrance.transform.SetParent(roomRoot.transform, false);
        entrance.transform.position = new Vector3(0f, 0f, 0f);

        var exit = new GameObject("ExitAnchor");
        exit.transform.SetParent(roomRoot.transform, false);
        exit.transform.position = new Vector3(36f, 0f, 0f);

        var entranceSealGo = CreateSeal("EntranceSeal", roomRoot.transform, new Vector3(-0.5f, 1.5f, 0f), new Vector3(1f, 3f, 6f));
        var exitSealGo = CreateSeal("ExitSeal", roomRoot.transform, new Vector3(36.5f, 1.5f, 0f), new Vector3(1f, 3f, 6f));

        var exitTriggerGo = new GameObject("ExitTrigger");
        exitTriggerGo.transform.SetParent(roomRoot.transform, false);
        exitTriggerGo.transform.position = new Vector3(37.5f, 1f, 0f);
        var box = exitTriggerGo.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(1.5f, 2f, 4f);
        var exitTrigger = exitTriggerGo.AddComponent<RoomExitTrigger>();

        var so = new SerializedObject(controller);
        so.FindProperty("roomType").enumValueIndex = (int)RoomType.Gap;
        so.FindProperty("entranceAnchor").objectReferenceValue = entrance.transform;
        so.FindProperty("exitAnchor").objectReferenceValue = exit.transform;
        so.FindProperty("entranceSeal").objectReferenceValue = entranceSealGo.GetComponent<RoomSeal>();
        so.FindProperty("exitSeal").objectReferenceValue = exitSealGo.GetComponent<RoomSeal>();
        so.FindProperty("exitTrigger").objectReferenceValue = exitTrigger;
        so.FindProperty("roomId").stringValue = "GapStub";
        so.FindProperty("signalBus").objectReferenceValue = signalBus;
        so.FindProperty("clearTargets").arraySize = 0;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, path);
    }

    private static GameObject CreateSeal(string name, Transform parent, Vector3 position, Vector3 scale)
    {
        var sealRoot = new GameObject(name);
        sealRoot.transform.SetParent(parent, false);
        sealRoot.transform.position = position;

        var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        blocker.name = "Blocker";
        blocker.transform.SetParent(sealRoot.transform, false);
        blocker.transform.localPosition = Vector3.zero;
        blocker.transform.localScale = scale;

        var seal = sealRoot.AddComponent<RoomSeal>();
        var so = new SerializedObject(seal);
        var blockers = so.FindProperty("blockers");
        blockers.arraySize = 1;
        blockers.GetArrayElementAtIndex(0).objectReferenceValue = blocker;
        var colliders = so.FindProperty("blockerColliders");
        colliders.arraySize = 1;
        colliders.GetArrayElementAtIndex(0).objectReferenceValue = blocker.GetComponent<Collider>();
        so.ApplyModifiedPropertiesWithoutUndo();
        seal.SetSealed(true);
        return sealRoot;
    }

    private static void UpdateChainAsset()
    {
        var chain = AssetDatabase.LoadAssetAtPath<EncounterChainDefinition>(ChainAssetPath);
        if (chain == null)
        {
            chain = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            AssetDatabase.CreateAsset(chain, ChainAssetPath);
        }

        chain.SetEntries(new[]
        {
            new EncounterChainEntry(RoomType.Gap, "GapStub"),
            new EncounterChainEntry(RoomType.Horde, "HordeStub"),
            new EncounterChainEntry(RoomType.Horde, "HordeStub"),
            new EncounterChainEntry(RoomType.Elite, "EliteStub"),
            new EncounterChainEntry(RoomType.Shop, "ShopStub"),
            new EncounterChainEntry(RoomType.Horde, "HordeStub"),
            new EncounterChainEntry(RoomType.Boss, "BossStub"),
        });
        EditorUtility.SetDirty(chain);
    }

    private static void EnsureInBuildSettings(string scenePath)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == scenePath))
        {
            return;
        }

        // Insert after RunShell (index 1) so Hub/RunShell stay first.
        var insertAt = Mathf.Min(2, scenes.Count);
        scenes.Insert(insertAt, new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
