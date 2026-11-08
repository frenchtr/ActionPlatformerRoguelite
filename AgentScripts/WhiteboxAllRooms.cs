using System;
using System.Collections.Generic;
using System.Linq;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;

/// <summary>
/// Rebuilds Hub + all APR-20 stub rooms as ProBuilder whitebox shells per Docs/level-design-rules.md.
/// unity command script run --file AgentScripts/WhiteboxAllRooms.cs --entry WhiteboxAllRooms.Build
/// </summary>
public static class WhiteboxAllRooms
{
    // ~10× prior stub footprints so rooms read as large arenas, not closets.
    // Doors stay player-scale so the capsule can still walk through.
    private const float FloorThickness = 2f;
    private const float WallThickness = 2f;
    private const float PlayDepth = 12f;
    private const float CeilingHeight = 40f;
    private const float DoorWidth = 4f;
    private const float DoorHeight = 5f;

    private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";
    private const string ChainAssetPath = "Assets/Runtime/Run/Apr20 Encounter Chain.asset";
    private const string RunSessionPath = "Assets/Runtime/Run/Run Session.asset";
    private const string StarterKitPath = "Assets/Runtime/Run/Resources/DefaultStarterKit.asset";
    private const string WalletPath = "Assets/Runtime/Run/Meta Currency Wallet.asset";
    private const string PlayerPrefabPath = "Assets/Runtime/PlayerCharacter/PlayerCharacter.prefab";
    private const string MainCameraPrefabPath = "Assets/Runtime/PlayerCharacter/Main Camera.prefab";
    private const string VirtualCameraPrefabPath = "Assets/Runtime/PlayerCharacter/DefaultVirtualCamera.prefab";
    private const string UiRootPrefabPath = "Assets/Runtime/UI/UIRoot.prefab";

    private static Material s_WhiteboxMaterial;

    public static string Build()
    {
        s_WhiteboxMaterial = BuiltinMaterials.defaultMaterial;
        var signalBus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);

        var chain = AssetDatabase.LoadAssetAtPath<EncounterChainDefinition>(ChainAssetPath)
                    ?? ScriptableObject.CreateInstance<EncounterChainDefinition>();
        if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(chain)))
        {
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
        AssetDatabase.SaveAssets();

        var hub = BuildHub(
            "Assets/Scenes/Hub/Hub.unity",
            AssetDatabase.LoadAssetAtPath<RunSession>(RunSessionPath),
            AssetDatabase.LoadAssetAtPath<StarterKitDefinition>(StarterKitPath),
            signalBus,
            AssetDatabase.LoadAssetAtPath<MetaCurrencyWallet>(WalletPath),
            chain);

        // Gap = quiet downtime antechamber stub (auto-clears; walk out the far exit).
        // Placeholder until real downtime content lands — clear criteria is AutoClearCriteria.
        var gap = BuildEncounterRoom(
            "Assets/Scenes/Run/Rooms/GapStub.unity",
            RoomType.Gap,
            "GapStub",
            width: 140,
            hasExit: true,
            clearTargetCount: 0,
            elite: false,
            landmark: true,
            signalBus);

        var horde = BuildEncounterRoom(
            "Assets/Scenes/Run/Rooms/HordeStub.unity",
            RoomType.Horde,
            "HordeStub",
            width: 240,
            hasExit: true,
            clearTargetCount: 1,
            elite: false,
            landmark: false,
            signalBus);

        var elite = BuildEncounterRoom(
            "Assets/Scenes/Run/Rooms/EliteStub.unity",
            RoomType.Elite,
            "EliteStub",
            width: 180,
            hasExit: true,
            clearTargetCount: 1,
            elite: true,
            landmark: true,
            signalBus);

        var shop = BuildEncounterRoom(
            "Assets/Scenes/Run/Rooms/ShopStub.unity",
            RoomType.Shop,
            "ShopStub",
            width: 120,
            hasExit: true,
            clearTargetCount: 0,
            elite: false,
            landmark: false,
            signalBus);

        var boss = BuildEncounterRoom(
            "Assets/Scenes/Run/Rooms/BossStub.unity",
            RoomType.Boss,
            "BossStub",
            width: 220,
            hasExit: false,
            clearTargetCount: 1,
            elite: false,
            landmark: true,
            signalBus);

        // Keep RunShell as a floor-backed bootstrap for legacy Single-load; Hub is the real shell.
        var shell = BuildRunShellCompat(
            "Assets/Scenes/Run/RunShell.unity",
            signalBus,
            AssetDatabase.LoadAssetAtPath<MetaCurrencyWallet>(WalletPath),
            AssetDatabase.LoadAssetAtPath<RunSession>(RunSessionPath),
            chain);

        WireRunControllerInScene(hub, chain, beginOnStart: false, hubIsShell: true);
        WireRunControllerInScene(shell, chain, beginOnStart: true, hubIsShell: false);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(hub, true),
            new EditorBuildSettingsScene(shell, true),
            new EditorBuildSettingsScene(gap, true),
            new EditorBuildSettingsScene(horde, true),
            new EditorBuildSettingsScene(elite, true),
            new EditorBuildSettingsScene(shop, true),
            new EditorBuildSettingsScene(boss, true),
        };

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return string.Join("\n", new[] { hub, shell, gap, horde, elite, shop, boss });
    }

    private static string BuildHub(
        string path,
        RunSession runSession,
        StarterKitDefinition starterKit,
        ScriptableSignalBus signalBus,
        MetaCurrencyWallet wallet,
        EncounterChainDefinition chain)
    {
        const float width = 160f;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("Hub");
        BuildEnclosedShell(root.transform, width, hasEntrance: true, hasExit: true, namePrefix: "Hub");

        var exitAnchor = new GameObject("HubExitAnchor");
        exitAnchor.transform.SetParent(root.transform, false);
        exitAnchor.transform.position = new Vector3(width - 2f, 0f, 0f);

        var beginGo = new GameObject("BeginRunTrigger");
        beginGo.transform.SetParent(root.transform, false);
        beginGo.transform.position = new Vector3(width - 8f, DoorHeight * 0.5f, 0f);
        var box = beginGo.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(6f, DoorHeight, DoorWidth);
        var begin = beginGo.AddComponent<HubBeginRunTrigger>();

        var runRoot = new GameObject("RunShell");
        var runController = runRoot.AddComponent<RunController>();
        runRoot.AddComponent<DebugRoomClearButton>();
        var tracker = runRoot.AddComponent<RunEndTrackerBehaviour>();

        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        GameObject player = null;
        if (playerPrefab != null)
        {
            player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.name = "PlayerCharacter";
            player.tag = "Player";
            player.transform.position = new Vector3(3f, 0f, 0f);
            EnsureCameraUnpackList(player);
        }

        InstantiateUi();
        CreateDirectionalLight();

        var beginSo = new SerializedObject(begin);
        beginSo.FindProperty("runSession").objectReferenceValue = runSession;
        beginSo.FindProperty("starterKit").objectReferenceValue = starterKit;
        beginSo.FindProperty("runController").objectReferenceValue = runController;
        beginSo.ApplyModifiedPropertiesWithoutUndo();

        var trackerSo = new SerializedObject(tracker);
        trackerSo.FindProperty("player").objectReferenceValue =
            player != null ? player.GetComponent<HealthBehaviour>() : null;
        trackerSo.FindProperty("signalBus").objectReferenceValue = signalBus;
        trackerSo.FindProperty("wallet").objectReferenceValue = wallet;
        trackerSo.FindProperty("runSession").objectReferenceValue = runSession;
        trackerSo.ApplyModifiedPropertiesWithoutUndo();

        var hubExitSeal = FindChildSeal(root.transform, "ExitSeal");
        runController.EditorConfigure(
            chain,
            player != null ? player.transform : null,
            exitAnchor.transform,
            tracker,
            autoBegin: false,
            hubExitRoomSeal: hubExitSeal);
        EditorUtility.SetDirty(runController);

        var debugSo = new SerializedObject(runRoot.GetComponent<DebugRoomClearButton>());
        debugSo.FindProperty("runController").objectReferenceValue = runController;
        debugSo.ApplyModifiedPropertiesWithoutUndo();

        // Brief note for the skill checklist.
        var brief = new GameObject("Brief_Hub");
        brief.transform.SetParent(root.transform, false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, path);
        return path;
    }

    private static string BuildRunShellCompat(
        string path,
        ScriptableSignalBus signalBus,
        MetaCurrencyWallet wallet,
        RunSession runSession,
        EncounterChainDefinition chain)
    {
        // Legacy Single-load entry: must include a floor so the player does not freefall
        // before the first additive room lands. Prefer Hub as the real shell.
        const float width = 140f;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var shellRoot = new GameObject("RunShellPlatform");
        BuildEnclosedShell(shellRoot.transform, width, hasEntrance: false, hasExit: true, namePrefix: "RunShell");

        var exitAnchor = new GameObject("HubExitAnchor");
        exitAnchor.transform.SetParent(shellRoot.transform, false);
        exitAnchor.transform.position = new Vector3(width - 2f, 0f, 0f);

        var runRoot = new GameObject("RunShell");
        var runController = runRoot.AddComponent<RunController>();
        runRoot.AddComponent<DebugRoomClearButton>();
        var tracker = runRoot.AddComponent<RunEndTrackerBehaviour>();

        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        GameObject player = null;
        if (playerPrefab != null)
        {
            player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.name = "PlayerCharacter";
            player.tag = "Player";
            player.transform.position = new Vector3(3f, 0f, 0f);
            EnsureCameraUnpackList(player);
        }

        InstantiateUi();
        CreateDirectionalLight();

        var trackerSo = new SerializedObject(tracker);
        trackerSo.FindProperty("player").objectReferenceValue =
            player != null ? player.GetComponent<HealthBehaviour>() : null;
        trackerSo.FindProperty("signalBus").objectReferenceValue = signalBus;
        trackerSo.FindProperty("wallet").objectReferenceValue = wallet;
        trackerSo.FindProperty("runSession").objectReferenceValue = runSession;
        trackerSo.ApplyModifiedPropertiesWithoutUndo();

        var shellExitSeal = FindChildSeal(shellRoot.transform, "ExitSeal");
        runController.EditorConfigure(
            chain,
            player != null ? player.transform : null,
            exitAnchor.transform,
            tracker,
            autoBegin: true,
            hubExitRoomSeal: shellExitSeal);
        EditorUtility.SetDirty(runController);

        var debugSo = new SerializedObject(runRoot.GetComponent<DebugRoomClearButton>());
        debugSo.FindProperty("runController").objectReferenceValue = runController;
        debugSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, path);
        return path;
    }

    private static string BuildEncounterRoom(
        string path,
        RoomType roomType,
        string roomId,
        float width,
        bool hasExit,
        int clearTargetCount,
        bool elite,
        bool landmark,
        ScriptableSignalBus signalBus)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var roomRoot = new GameObject($"Room_{roomType}");
        var controller = roomRoot.AddComponent<RoomController>();

        // Geometry-only parent (not a gameplay room). Named clearly so it is not mistaken for RunShell.
        var shell = new GameObject("WhiteboxGeometry");
        shell.transform.SetParent(roomRoot.transform, false);
        var seals = BuildEnclosedShell(shell.transform, width, hasEntrance: true, hasExit: hasExit, namePrefix: roomType.ToString());

        var entrance = new GameObject("EntranceAnchor");
        entrance.transform.SetParent(roomRoot.transform, false);
        entrance.transform.position = new Vector3(1f, 0f, 0f);

        var exit = new GameObject("ExitAnchor");
        exit.transform.SetParent(roomRoot.transform, false);
        exit.transform.position = new Vector3(width - 1f, 0f, 0f);

        // Entrance trigger: past the door throat so sealing the previous exit / this entrance
        // closes the gate *behind* the player, not in their face while they cross.
        var entranceTriggerGo = new GameObject("EntranceTrigger");
        entranceTriggerGo.transform.SetParent(roomRoot.transform, false);
        entranceTriggerGo.transform.position = new Vector3(WallThickness + 3f, DoorHeight * 0.5f, 0f);
        var entranceBox = entranceTriggerGo.AddComponent<BoxCollider>();
        entranceBox.isTrigger = true;
        entranceBox.size = new Vector3(2f, DoorHeight, DoorWidth);
        var entranceTrigger = entranceTriggerGo.AddComponent<RoomEntranceTrigger>();
        // Preloaded neighbours start sealed; trigger arms when previous room opens this entrance.
        entranceTrigger.SetArmed(false);

        if (landmark)
        {
            var landmarkName = roomType switch
            {
                RoomType.Boss => "Landmark_BossMass",
                RoomType.Elite => "Landmark_EliteMass",
                RoomType.Gap => "Landmark_Bench",
                _ => "Landmark_Mass",
            };
            var landmarkSize = roomType == RoomType.Boss
                ? new Vector3(40f, 20f, 12f)
                : roomType == RoomType.Gap
                    ? new Vector3(30f, 8f, 10f)
                    : new Vector3(20f, 16f, 10f);
            var landmarkY = roomType == RoomType.Gap ? 4f : 8f;
            CreateBox(landmarkName, shell.transform, new Vector3(width * 0.5f, landmarkY, 0f), landmarkSize);
        }

        var targets = new List<RoomClearTarget>();
        for (var i = 0; i < clearTargetCount; i++)
        {
            var targetGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            targetGo.name = elite ? "StubElite" : (roomType == RoomType.Boss ? "StubBoss" : $"StubChaff_{i}");
            targetGo.transform.SetParent(roomRoot.transform, false);
            targetGo.transform.position = new Vector3(width * 0.5f + i * 2f, 1f, 0f);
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
        so.FindProperty("entranceSeal").objectReferenceValue = seals.entranceSeal;
        so.FindProperty("exitSeal").objectReferenceValue = seals.exitSeal;
        so.FindProperty("entranceTrigger").objectReferenceValue = entranceTrigger;
        so.FindProperty("roomId").stringValue = roomId;
        so.FindProperty("signalBus").objectReferenceValue = signalBus;
        var targetsProp = so.FindProperty("clearTargets");
        targetsProp.arraySize = targets.Count;
        for (var i = 0; i < targets.Count; i++)
        {
            targetsProp.GetArrayElementAtIndex(i).objectReferenceValue = targets[i];
        }

        so.ApplyModifiedPropertiesWithoutUndo();

        var brief = new GameObject($"Brief_{roomType}");
        brief.transform.SetParent(roomRoot.transform, false);

        EditorSceneManager.SaveScene(scene, path);
        return path;
    }

    private struct ShellSeals
    {
        public RoomSeal entranceSeal;
        public RoomSeal exitSeal;
    }

    private static ShellSeals BuildEnclosedShell(
        Transform parent,
        float width,
        bool hasEntrance,
        bool hasExit,
        string namePrefix)
    {
        // Floor top at y=0. Ceiling underside at y=CeilingHeight.
        CreateBox("Floor", parent, new Vector3(width * 0.5f, -FloorThickness * 0.5f, 0f), new Vector3(width, FloorThickness, PlayDepth));
        CreateBox("Ceiling", parent, new Vector3(width * 0.5f, CeilingHeight + FloorThickness * 0.5f, 0f), new Vector3(width, FloorThickness, PlayDepth));

        // Thin back plane behind the play plane (away from camera at -Z).
        CreateBox("Backdrop", parent, new Vector3(width * 0.5f, CeilingHeight * 0.5f, PlayDepth * 0.5f + 0.5f), new Vector3(width, CeilingHeight, 1f));

        BuildEndWall(parent, xCenter: -WallThickness * 0.5f, width, hasDoor: hasEntrance, name: "Gate_Entrance");
        BuildEndWall(parent, xCenter: width + WallThickness * 0.5f, width, hasDoor: hasExit, name: "Gate_Exit");

        RoomSeal entranceSeal = null;
        RoomSeal exitSeal = null;
        if (hasEntrance)
        {
            entranceSeal = CreateDoorSeal(parent, "EntranceSeal", new Vector3(0f, DoorHeight * 0.5f, 0f));
        }

        if (hasExit)
        {
            exitSeal = CreateDoorSeal(parent, "ExitSeal", new Vector3(width, DoorHeight * 0.5f, 0f));
        }

        return new ShellSeals { entranceSeal = entranceSeal, exitSeal = exitSeal };
    }

    private static void BuildEndWall(Transform parent, float xCenter, float roomWidth, bool hasDoor, string name)
    {
        var wallRoot = new GameObject(name);
        wallRoot.transform.SetParent(parent, false);

        if (!hasDoor)
        {
            CreateBox("Wall", wallRoot.transform, new Vector3(xCenter, CeilingHeight * 0.5f, 0f), new Vector3(WallThickness, CeilingHeight, PlayDepth));
            return;
        }

        // Door 2 wide (Z) × 3 high, centered on play plane; side fills + header.
        var sideDepth = (PlayDepth - DoorWidth) * 0.5f;
        if (sideDepth >= 1f - 0.001f)
        {
            CreateBox("Wall_NegZ", wallRoot.transform, new Vector3(xCenter, CeilingHeight * 0.5f, -(DoorWidth * 0.5f + sideDepth * 0.5f)), new Vector3(WallThickness, CeilingHeight, sideDepth));
            CreateBox("Wall_PosZ", wallRoot.transform, new Vector3(xCenter, CeilingHeight * 0.5f, DoorWidth * 0.5f + sideDepth * 0.5f), new Vector3(WallThickness, CeilingHeight, sideDepth));
        }

        var headerHeight = CeilingHeight - DoorHeight;
        CreateBox(
            "Wall_Header",
            wallRoot.transform,
            new Vector3(xCenter, DoorHeight + headerHeight * 0.5f, 0f),
            new Vector3(WallThickness, headerHeight, DoorWidth));
    }

    private static RoomSeal CreateDoorSeal(Transform parent, string name, Vector3 position)
    {
        var sealRoot = new GameObject(name);
        sealRoot.transform.SetParent(parent, false);
        sealRoot.transform.position = position;

        var blockerMesh = CreateBox(
            "Blocker",
            sealRoot.transform,
            sealRoot.transform.position,
            new Vector3(WallThickness, DoorHeight, DoorWidth));
        blockerMesh.transform.localPosition = Vector3.zero;
        blockerMesh.transform.localRotation = Quaternion.identity;

        var seal = sealRoot.AddComponent<RoomSeal>();
        var so = new SerializedObject(seal);
        var blockers = so.FindProperty("blockers");
        blockers.arraySize = 1;
        blockers.GetArrayElementAtIndex(0).objectReferenceValue = blockerMesh;
        var colliders = so.FindProperty("blockerColliders");
        colliders.arraySize = 1;
        colliders.GetArrayElementAtIndex(0).objectReferenceValue = blockerMesh.GetComponent<Collider>();
        so.ApplyModifiedPropertiesWithoutUndo();
        seal.SetSealed(true);
        return seal;
    }

    private static GameObject CreateBox(string name, Transform parent, Vector3 center, Vector3 size)
    {
        // Snap to whole units.
        size = new Vector3(Mathf.Round(size.x), Mathf.Round(size.y), Mathf.Round(size.z));
        size = new Vector3(Mathf.Max(1f, size.x), Mathf.Max(1f, size.y), Mathf.Max(1f, size.z));
        center = new Vector3(Mathf.Round(center.x * 2f) / 2f, Mathf.Round(center.y * 2f) / 2f, Mathf.Round(center.z * 2f) / 2f);

        var mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
        mesh.gameObject.name = name;
        mesh.transform.SetParent(parent, false);
        mesh.transform.position = center;

        var renderer = mesh.GetComponent<MeshRenderer>();
        if (renderer != null && s_WhiteboxMaterial != null)
        {
            renderer.sharedMaterial = s_WhiteboxMaterial;
        }

        // Ensure collision for KCC.
        if (mesh.GetComponent<MeshCollider>() == null)
        {
            var col = mesh.gameObject.AddComponent<MeshCollider>();
            col.sharedMesh = mesh.GetComponent<MeshFilter>().sharedMesh;
        }

        mesh.ToMesh();
        mesh.Refresh();
        return mesh.gameObject;
    }

    private static void EnsureCameraUnpackList(GameObject player)
    {
        var unpack = player.GetComponent<TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter.UnpackTransformsOnStart>();
        if (unpack == null)
        {
            unpack = player.AddComponent<TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter.UnpackTransformsOnStart>();
        }

        // Prefab already nests cameras; just refresh the unpack list from current children.
        var list = new List<Transform>();
        foreach (Transform child in player.transform)
        {
            if (child.name is "Main Camera" or "DefaultVirtualCamera")
            {
                list.Add(child);
            }
        }

        // If the prefab was not yet nested, instantiate once.
        if (list.Count == 0)
        {
            var mainCamPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MainCameraPrefabPath);
            if (mainCamPrefab != null)
            {
                var mainCam = (GameObject)PrefabUtility.InstantiatePrefab(mainCamPrefab, player.transform);
                mainCam.name = "Main Camera";
                mainCam.transform.localPosition = new Vector3(0f, 4f, -14f);
                list.Add(mainCam.transform);
            }

            var vcamPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VirtualCameraPrefabPath);
            if (vcamPrefab != null)
            {
                var vcam = (GameObject)PrefabUtility.InstantiatePrefab(vcamPrefab, player.transform);
                vcam.name = "DefaultVirtualCamera";
                vcam.transform.localPosition = new Vector3(0f, 4f, -14f);
                list.Add(vcam.transform);
            }
        }

        var so = new SerializedObject(unpack);
        var prop = so.FindProperty("transformsToUnpack");
        prop.arraySize = list.Count;
        for (var i = 0; i < list.Count; i++)
        {
            prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
        }

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void InstantiateUi()
    {
        var uiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(UiRootPrefabPath);
        if (uiPrefab != null)
        {
            PrefabUtility.InstantiatePrefab(uiPrefab);
        }
    }

    private static void CreateDirectionalLight()
    {
        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private static void WireRunControllerInScene(
        string scenePath,
        EncounterChainDefinition chain,
        bool beginOnStart,
        bool hubIsShell)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var runController = UnityEngine.Object.FindFirstObjectByType<RunController>();
        if (runController == null)
        {
            return;
        }

        var so = new SerializedObject(runController);
        so.Update();
        var player = so.FindProperty("playerRoot").objectReferenceValue as Transform;
        var tracker = so.FindProperty("runEndTracker").objectReferenceValue as RunEndTrackerBehaviour;
        var exit = GameObject.Find("HubExitAnchor");
        var hubExit = exit != null
            ? exit.transform
            : so.FindProperty("hubExitAnchor").objectReferenceValue as Transform;
        var hubExitSeal = UnityEngine.Object.FindObjectsByType<RoomSeal>(FindObjectsSortMode.None)
            .FirstOrDefault(seal => seal.name == "ExitSeal" && seal.GetComponentInParent<RoomController>() == null);

        runController.EditorConfigure(chain, player, hubExit, tracker, beginOnStart, hubExitSeal);
        EditorUtility.SetDirty(runController);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static RoomSeal FindChildSeal(Transform root, string sealName)
    {
        foreach (var seal in root.GetComponentsInChildren<RoomSeal>(true))
        {
            if (seal.name == sealName)
            {
                return seal;
            }
        }

        return null;
    }
}
