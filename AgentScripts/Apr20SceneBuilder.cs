using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-shot authoring for APR-20 stub Hub / RunShell / room scenes and the linear chain asset.
/// Invoked via: unity command script run --file AgentScripts/Apr20SceneBuilder.cs --entry Apr20SceneBuilder.Build
/// </summary>
public static class Apr20SceneBuilder
{
    private const string PlayerPrefabPath = "Assets/Runtime/PlayerCharacter/PlayerCharacter.prefab";
    private const string MainCameraPrefabPath = "Assets/Runtime/PlayerCharacter/Main Camera.prefab";
    private const string VirtualCameraPrefabPath = "Assets/Runtime/PlayerCharacter/DefaultVirtualCamera.prefab";
    private const string UiRootPrefabPath = "Assets/Runtime/UI/UIRoot.prefab";
    private const string ChainAssetPath = "Assets/Runtime/Run/Apr20 Encounter Chain.asset";
    private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";
    private const string WalletPath = "Assets/Runtime/Run/Meta Currency Wallet.asset";
    private const string RunSessionPath = "Assets/Runtime/Run/Run Session.asset";
    private const string StarterKitPath = "Assets/Runtime/Run/Resources/DefaultStarterKit.asset";

    public static string Build()
    {
        Directory.CreateDirectory("Assets/Scenes/Hub");
        Directory.CreateDirectory("Assets/Scenes/Run/Rooms");
        Directory.CreateDirectory("Assets/Runtime/Run");

        var signalBus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
        var wallet = AssetDatabase.LoadAssetAtPath<MetaCurrencyWallet>(WalletPath);
        var runSession = AssetDatabase.LoadAssetAtPath<RunSession>(RunSessionPath);
        var starterKit = AssetDatabase.LoadAssetAtPath<StarterKitDefinition>(StarterKitPath);

        var gapPath = BuildRoomScene(
            "Assets/Scenes/Run/Rooms/GapStub.unity",
            RoomType.Gap,
            "GapStub",
            hasExit: true,
            clearTargetCount: 0,
            elite: false,
            signalBus,
            floorLength: 40f);
        var hordePath = BuildRoomScene(
            "Assets/Scenes/Run/Rooms/HordeStub.unity",
            RoomType.Horde,
            "HordeStub",
            hasExit: true,
            clearTargetCount: 1,
            elite: false,
            signalBus);
        var elitePath = BuildRoomScene(
            "Assets/Scenes/Run/Rooms/EliteStub.unity",
            RoomType.Elite,
            "EliteStub",
            hasExit: true,
            clearTargetCount: 1,
            elite: true,
            signalBus);
        var shopPath = BuildRoomScene(
            "Assets/Scenes/Run/Rooms/ShopStub.unity",
            RoomType.Shop,
            "ShopStub",
            hasExit: true,
            clearTargetCount: 0,
            elite: false,
            signalBus);
        var bossPath = BuildRoomScene(
            "Assets/Scenes/Run/Rooms/BossStub.unity",
            RoomType.Boss,
            "BossStub",
            hasExit: false,
            clearTargetCount: 1,
            elite: false,
            signalBus);

        var hubPath = BuildHubScene("Assets/Scenes/Hub/Hub.unity", runSession, starterKit);
        var shellPath = BuildRunShellScene(
            "Assets/Scenes/Run/RunShell.unity",
            signalBus,
            wallet,
            runSession);

        var chain = CreateOrUpdateChainAsset(ChainAssetPath, new[]
        {
            new EncounterChainEntry(RoomType.Gap, "GapStub"),
            new EncounterChainEntry(RoomType.Horde, "HordeStub"),
            new EncounterChainEntry(RoomType.Horde, "HordeStub"),
            new EncounterChainEntry(RoomType.Elite, "EliteStub"),
            new EncounterChainEntry(RoomType.Shop, "ShopStub"),
            new EncounterChainEntry(RoomType.Horde, "HordeStub"),
            new EncounterChainEntry(RoomType.Boss, "BossStub"),
        });

        WireRunShell(shellPath, chain);

        var buildScenes = new[]
        {
            hubPath,
            shellPath,
            gapPath,
            hordePath,
            elitePath,
            shopPath,
            bossPath,
        };

        ConfigureBuildSettings(buildScenes);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return string.Join("\n", buildScenes.Concat(new[] { ChainAssetPath }));
    }

    private static string BuildHubScene(string path, RunSession runSession, StarterKitDefinition starterKit)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.position = new Vector3(0f, -0.5f, 0f);
        floor.transform.localScale = new Vector3(20f, 1f, 8f);

        var triggerGo = new GameObject("BeginRunTrigger");
        triggerGo.transform.position = new Vector3(4f, 1f, 0f);
        var box = triggerGo.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(2f, 2f, 2f);
        var begin = triggerGo.AddComponent<HubBeginRunTrigger>();
        var beginSo = new SerializedObject(begin);
        beginSo.FindProperty("runSession").objectReferenceValue = runSession;
        beginSo.FindProperty("starterKit").objectReferenceValue = starterKit;
        beginSo.ApplyModifiedPropertiesWithoutUndo();

        var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = "BeginRunMarker";
        marker.transform.SetParent(triggerGo.transform, false);
        marker.transform.localScale = new Vector3(1.2f, 0.1f, 1.2f);
        UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());

        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (playerPrefab != null)
        {
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.name = "PlayerCharacter";
            player.tag = "Player";
            player.transform.position = new Vector3(-3f, 0f, 0f);
        }

        InstantiateCameras();
        EditorSceneManager.SaveScene(scene, path);
        return path;
    }

    private static string BuildRunShellScene(
        string path,
        ScriptableSignalBus signalBus,
        MetaCurrencyWallet wallet,
        RunSession runSession)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var root = new GameObject("RunShell");
        var runController = root.AddComponent<RunController>();
        root.AddComponent<DebugRoomClearButton>();
        var trackerBehaviour = root.AddComponent<RunEndTrackerBehaviour>();

        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        GameObject player = null;
        if (playerPrefab != null)
        {
            player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.name = "PlayerCharacter";
            player.tag = "Player";
            player.transform.position = Vector3.zero;
        }

        InstantiateCameras();

        var uiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(UiRootPrefabPath);
        if (uiPrefab != null)
        {
            PrefabUtility.InstantiatePrefab(uiPrefab);
        }

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        HealthBehaviour playerHealth = null;
        if (player != null)
        {
            playerHealth = player.GetComponent<HealthBehaviour>();
        }

        var trackerSo = new SerializedObject(trackerBehaviour);
        trackerSo.FindProperty("player").objectReferenceValue = playerHealth;
        trackerSo.FindProperty("signalBus").objectReferenceValue = signalBus;
        trackerSo.FindProperty("wallet").objectReferenceValue = wallet;
        trackerSo.FindProperty("runSession").objectReferenceValue = runSession;
        trackerSo.ApplyModifiedPropertiesWithoutUndo();

        var runSo = new SerializedObject(runController);
        runSo.FindProperty("playerRoot").objectReferenceValue = player != null ? player.transform : null;
        runSo.FindProperty("runEndTracker").objectReferenceValue = trackerBehaviour;
        runSo.ApplyModifiedPropertiesWithoutUndo();

        var debugSo = new SerializedObject(root.GetComponent<DebugRoomClearButton>());
        debugSo.FindProperty("runController").objectReferenceValue = runController;
        debugSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, path);
        return path;
    }

    private static void WireRunShell(string shellPath, EncounterChainDefinition chain)
    {
        var scene = EditorSceneManager.OpenScene(shellPath, OpenSceneMode.Single);
        var runController = UnityEngine.Object.FindFirstObjectByType<RunController>();
        if (runController == null)
        {
            throw new InvalidOperationException("RunShell is missing RunController.");
        }

        var so = new SerializedObject(runController);
        so.FindProperty("chainDefinition").objectReferenceValue = chain;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scene);
    }

    private static string BuildRoomScene(
        string path,
        RoomType roomType,
        string roomId,
        bool hasExit,
        int clearTargetCount,
        bool elite,
        ScriptableSignalBus signalBus,
        float floorLength = 24f)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var roomRoot = new GameObject($"Room_{roomType}");
        var controller = roomRoot.AddComponent<RoomController>();

        var exitX = floorLength - 4f;
        var floorCenterX = floorLength * 0.5f - 2f;

        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(roomRoot.transform, false);
        floor.transform.position = new Vector3(floorCenterX, -0.5f, 0f);
        floor.transform.localScale = new Vector3(floorLength, 1f, 8f);

        var entrance = new GameObject("EntranceAnchor");
        entrance.transform.SetParent(roomRoot.transform, false);
        entrance.transform.position = new Vector3(0f, 0f, 0f);

        var exit = new GameObject("ExitAnchor");
        exit.transform.SetParent(roomRoot.transform, false);
        exit.transform.position = new Vector3(exitX, 0f, 0f);

        var entranceSealGo = CreateSeal("EntranceSeal", roomRoot.transform, new Vector3(-0.5f, 1.5f, 0f), new Vector3(1f, 3f, 6f));
        RoomSeal exitSeal = null;
        RoomExitTrigger exitTrigger = null;

        if (hasExit)
        {
            var exitSealGo = CreateSeal("ExitSeal", roomRoot.transform, new Vector3(exitX + 0.5f, 1.5f, 0f), new Vector3(1f, 3f, 6f));
            exitSeal = exitSealGo.GetComponent<RoomSeal>();

            var exitTriggerGo = new GameObject("ExitTrigger");
            exitTriggerGo.transform.SetParent(roomRoot.transform, false);
            exitTriggerGo.transform.position = new Vector3(exitX + 1.5f, 1f, 0f);
            var box = exitTriggerGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.5f, 2f, 4f);
            exitTrigger = exitTriggerGo.AddComponent<RoomExitTrigger>();
        }

        var targets = new List<RoomClearTarget>();
        for (var i = 0; i < clearTargetCount; i++)
        {
            var targetGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            targetGo.name = elite ? "StubElite" : (roomType == RoomType.Boss ? "StubBoss" : $"StubChaff_{i}");
            targetGo.transform.SetParent(roomRoot.transform, false);
            targetGo.transform.position = new Vector3(10f + i * 2f, 1f, 0f);
            var health = targetGo.AddComponent<HealthBehaviour>();
            if (roomType == RoomType.Boss)
            {
                targetGo.AddComponent<BossMarker>();
            }

            var clearTarget = targetGo.AddComponent<RoomClearTarget>();
            var healthSo = new SerializedObject(health);
            healthSo.FindProperty("baseMaximum").floatValue = roomType == RoomType.Boss ? 30f : (elite ? 20f : 10f);
            healthSo.FindProperty("signalBus").objectReferenceValue = signalBus;
            healthSo.ApplyModifiedPropertiesWithoutUndo();

            var clearSo = new SerializedObject(clearTarget);
            clearSo.FindProperty("healthBehaviour").objectReferenceValue = health;
            clearSo.FindProperty("isElite").boolValue = elite;
            clearSo.ApplyModifiedPropertiesWithoutUndo();
            targets.Add(clearTarget);
        }

        var so = new SerializedObject(controller);
        so.FindProperty("roomType").enumValueIndex = (int)roomType;
        so.FindProperty("entranceAnchor").objectReferenceValue = entrance.transform;
        so.FindProperty("exitAnchor").objectReferenceValue = exit.transform;
        so.FindProperty("entranceSeal").objectReferenceValue = entranceSealGo.GetComponent<RoomSeal>();
        so.FindProperty("exitSeal").objectReferenceValue = exitSeal;
        so.FindProperty("exitTrigger").objectReferenceValue = exitTrigger;
        so.FindProperty("roomId").stringValue = roomId;
        so.FindProperty("signalBus").objectReferenceValue = signalBus;
        var targetsProp = so.FindProperty("clearTargets");
        targetsProp.arraySize = targets.Count;
        for (var i = 0; i < targets.Count; i++)
        {
            targetsProp.GetArrayElementAtIndex(i).objectReferenceValue = targets[i];
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scene, path);
        return path;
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

    private static void InstantiateCameras()
    {
        var mainCameraPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MainCameraPrefabPath);
        if (mainCameraPrefab != null)
        {
            PrefabUtility.InstantiatePrefab(mainCameraPrefab);
        }

        var virtualCameraPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VirtualCameraPrefabPath);
        if (virtualCameraPrefab != null)
        {
            PrefabUtility.InstantiatePrefab(virtualCameraPrefab);
        }
    }

    private static EncounterChainDefinition CreateOrUpdateChainAsset(string path, EncounterChainEntry[] entries)
    {
        var existing = AssetDatabase.LoadAssetAtPath<EncounterChainDefinition>(path);
        if (existing == null)
        {
            existing = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            AssetDatabase.CreateAsset(existing, path);
        }

        existing.SetEntries(entries);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    private static void ConfigureBuildSettings(string[] scenePaths)
    {
        EditorBuildSettings.scenes = scenePaths
            .Select(p => new EditorBuildSettingsScene(p, true))
            .ToArray();
    }
}
