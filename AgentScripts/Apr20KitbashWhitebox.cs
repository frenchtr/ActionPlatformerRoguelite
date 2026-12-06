using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Arena;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Hub;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.AbilityCooldown;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HealthBar;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ManaBar;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.SceneManagement;

/// <summary>
/// APR-20 one-shot: Gameplay composition root, Hub shell, and kitbash whitebox room scenes.
/// Boot note: in the Editor, load Hub + Gameplay (see <see cref="OpenHubAndGameplay"/>).
/// </summary>
public static class Apr20KitbashWhitebox
{
    private const string HubScenePath = "Assets/Scenes/Hub.unity";
    private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";
    private const string RoomsDir = "Assets/Scenes/Gameplay/Rooms";
    private const string ChainPath = "Assets/Runtime/Run/Apr20 Encounter Chain.asset";
    private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";
    private const string WalletPath = "Assets/Runtime/Run/Meta Currency Wallet.asset";
    private const string RunSessionPath = "Assets/Runtime/Run/Run Session.asset";
    private const string StarterKitPath = "Assets/Runtime/Run/Resources/DefaultStarterKit.asset";

    private const string PlayerPrefabPath = "Assets/Runtime/PlayerCharacter/PlayerCharacter.prefab";
    private const string MainCameraPrefabPath = "Assets/Runtime/PlayerCharacter/Main Camera.prefab";
    private const string VcamPrefabPath = "Assets/Runtime/PlayerCharacter/DefaultVirtualCamera.prefab";
    private const string GlobalVolumePrefabPath = "Assets/Runtime/PlayerCharacter/Global Volume.prefab";
    private const string UiRootPrefabPath = "Assets/Runtime/UI/UIRoot.prefab";
    private const string GatePrefabPath = "Assets/Runtime/Kitbash/Gate.prefab";
    private const string BossPrefabPath = "Assets/Runtime/Boss/Boss.prefab";

    private const int PlayDepthZ = 5;
    private const int CeilingHeight = 6;
    private const float DoorWidth = 3f;
    private const float DoorHeight = 3f;

    public static string Build()
    {
        var log = new StringBuilder();
        EnsureFolders(log);

        BuildGameplayScene(log);
        RebuildHubScene(log);
        BuildGateScene(log);
        BuildRoomScene(log, "TeachingHorde", RoomType.Horde, 20, false, false);
        BuildRoomScene(log, "Combat_01", RoomType.Horde, 24, true, false);
        BuildRoomScene(log, "Combat_02", RoomType.Horde, 20, false, false);
        BuildRoomScene(log, "Combat_03", RoomType.Horde, 20, false, false);
        BuildRoomScene(log, "Combat_04", RoomType.Horde, 20, false, false);
        BuildRoomScene(log, "Combat_05", RoomType.Horde, 20, false, false);
        BuildRoomScene(log, "Elite", RoomType.Elite, 18, false, true);
        BuildRoomScene(log, "Shop", RoomType.Shop, 12, false, false);
        BuildBossScene(log);

        var chainAsset = AssetDatabase.LoadAssetAtPath<EncounterChainDefinition>(ChainPath);
        UpdateEncounterChain(chainAsset, log);
        UpdateBuildSettings(log);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        log.AppendLine();
        log.AppendLine("Editor boot: Hub (single) + Gameplay (additive). Call Apr20KitbashWhitebox.OpenHubAndGameplay() or play from Hub with Gameplay in build.");
        return log.ToString().TrimEnd();
    }

    /// <summary>Refresh chain asset + build settings only (scenes already authored).</summary>
    public static string FinishWiring()
    {
        var log = new StringBuilder();
        UpdateEncounterChain(null, log);
        UpdateBuildSettings(log);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return log.ToString().TrimEnd();
    }

    /// <summary>Opens Hub then Gameplay additively for multi-scene editor play.</summary>
    public static string OpenHubAndGameplay()
    {
        EditorSceneManager.OpenScene(HubScenePath, OpenSceneMode.Single);
        if (!IsSceneOpen("Gameplay"))
        {
            EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Additive);
        }

        return "Opened Hub + Gameplay (additive).";
    }

    private static void EnsureFolders(StringBuilder log)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes/Gameplay"))
        {
            AssetDatabase.CreateFolder("Assets/Scenes", "Gameplay");
            log.AppendLine("Created Assets/Scenes/Gameplay");
        }

        if (!AssetDatabase.IsValidFolder(RoomsDir))
        {
            AssetDatabase.CreateFolder("Assets/Scenes/Gameplay", "Rooms");
            log.AppendLine($"Created {RoomsDir}");
        }
    }

    private static void BuildGameplayScene(StringBuilder log)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "Gameplay";

        CreateDirectionalLight(scene);

        var player = InstantiatePrefab(PlayerPrefabPath, scene);
        player.name = "PlayerCharacter";
        player.transform.position = new Vector3(-4f, 0f, 0f);

        var mainCam = InstantiatePrefab(MainCameraPrefabPath, scene);
        mainCam.name = "Main Camera";

        var vcam = InstantiatePrefab(VcamPrefabPath, scene);
        vcam.name = "DefaultVirtualCamera";
        var cinemachine = Object.FindFirstObjectByType<Unity.Cinemachine.CinemachineCamera>();
        if (cinemachine != null)
        {
            cinemachine.Follow = player.transform;
            EditorUtility.SetDirty(cinemachine);
        }

        InstantiatePrefab(GlobalVolumePrefabPath, scene);
        var uiRootGo = InstantiatePrefab(UiRootPrefabPath, scene);
        uiRootGo.name = "UIRoot";
        DisablePushOfferingOnStart(uiRootGo);

        var runSystems = new GameObject("RunSystems");
        SceneManager.MoveGameObjectToScene(runSystems, scene);

        var runController = runSystems.AddComponent<RunController>();
        var runEndTracker = runSystems.AddComponent<RunEndTrackerBehaviour>();

        var chain = AssetDatabase.LoadAssetAtPath<EncounterChainDefinition>(ChainPath);
        var signalBus = LoadAsset<ScriptableSignalBus>(SignalBusPath);
        var wallet = LoadAsset<MetaCurrencyWallet>(WalletPath);
        var runSession = LoadAsset<RunSession>(RunSessionPath);
        var starterKit = LoadAsset<StarterKitDefinition>(StarterKitPath);

        var health = player.GetComponent<HealthBehaviour>();
        var experience = player.GetComponent<ExperienceBehaviour>();

        var runSo = new SerializedObject(runController);
        runSo.FindProperty("encounterChainDefinition").objectReferenceValue = chain;
        runSo.FindProperty("beginOnStart").boolValue = false;
        runSo.FindProperty("runSession").objectReferenceValue = runSession;
        runSo.FindProperty("defaultStarterKit").objectReferenceValue = starterKit;
        runSo.FindProperty("playerRoot").objectReferenceValue = player.transform;
        runSo.FindProperty("runEndTracker").objectReferenceValue = runEndTracker;
        runSo.ApplyModifiedPropertiesWithoutUndo();

        var trackerSo = new SerializedObject(runEndTracker);
        trackerSo.FindProperty("player").objectReferenceValue = health;
        trackerSo.FindProperty("playerExperience").objectReferenceValue = experience;
        trackerSo.FindProperty("signalBus").objectReferenceValue = signalBus;
        trackerSo.FindProperty("wallet").objectReferenceValue = wallet;
        trackerSo.FindProperty("runSession").objectReferenceValue = runSession;
        trackerSo.ApplyModifiedPropertiesWithoutUndo();

        var bossClearGo = new GameObject("BossClearFlow");
        SceneManager.MoveGameObjectToScene(bossClearGo, scene);
        var bossClear = bossClearGo.AddComponent<BossClearFlowBehaviour>();
        var clearSo = new SerializedObject(bossClear);
        clearSo.FindProperty("signalBus").objectReferenceValue = signalBus;
        clearSo.FindProperty("runEndTracker").objectReferenceValue = runEndTracker;
        clearSo.FindProperty("uiRoot").objectReferenceValue = uiRootGo.GetComponent<UIRoot>();
        clearSo.ApplyModifiedPropertiesWithoutUndo();

        WireHud(player);

        SaveSceneAt(scene, GameplayScenePath);
        log.AppendLine(GameplayScenePath);
    }

    private static void RebuildHubScene(StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(HubScenePath, OpenSceneMode.Single);

        foreach (var root in scene.GetRootGameObjects().ToArray())
        {
            if (ShouldRemoveHubRoot(root.name))
            {
                Object.DestroyImmediate(root);
            }
        }

        CreateDirectionalLight(scene);

        var hubWidth = 18;
        var hubRoot = new GameObject("Hub");
        SceneManager.MoveGameObjectToScene(hubRoot, scene);

        var levelModule = hubRoot.AddComponent<LevelModule>();
        var room = hubRoot.AddComponent<Room>();
        room.Configure(RoomType.Home, "Hub");
        var hubRoomSo = new SerializedObject(room);
        hubRoomSo.FindProperty("levelModule").objectReferenceValue = levelModule;
        hubRoomSo.ApplyModifiedPropertiesWithoutUndo();

        var previous = CreateCouplerChild(hubRoot.transform, "PreviousRoom", CouplerLocalX(-hubWidth));
        var next = CreateCouplerChild(hubRoot.transform, "NextRoom", CouplerLocalX(hubWidth));

        var moduleSo = new SerializedObject(levelModule);
        moduleSo.FindProperty("next").objectReferenceValue = next;
        moduleSo.FindProperty("previous").objectReferenceValue = previous;
        moduleSo.ApplyModifiedPropertiesWithoutUndo();

        var shell = new GameObject("Shell");
        shell.transform.SetParent(hubRoot.transform, false);
        BuildEnclosedShell(shell.transform, hubWidth, PlayDepthZ, CeilingHeight, openWest: false, openEast: true);

        var brief = new GameObject("Brief_Hub");
        SceneManager.MoveGameObjectToScene(brief, scene);
        brief.transform.position = new Vector3(-4f, 1f, 0f);

        PlaceBeginRunInteractable(scene, hubWidth);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine(HubScenePath);
    }

    private static void PlaceBeginRunInteractable(Scene scene, int hubWidth)
    {
        var beginGo = new GameObject("BeginRunExit");
        SceneManager.MoveGameObjectToScene(beginGo, scene);
        // Sit just inside the east door so walking out of the hub starts the chain.
        beginGo.transform.position = new Vector3(hubWidth * 0.5f - 1f, 0.15f, 0f);

        var box = beginGo.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(3f, 2.8f, 4f);
        box.center = new Vector3(0f, 1.2f, 0f);

        var interactable = beginGo.AddComponent<BeginRunInteractable>();
        var runSession = LoadAsset<RunSession>(RunSessionPath);
        var starterKit = LoadAsset<StarterKitDefinition>(StarterKitPath);
        var interactSo = new SerializedObject(interactable);
        interactSo.FindProperty("runSession").objectReferenceValue = runSession;
        interactSo.FindProperty("starterKit").objectReferenceValue = starterKit;
        interactSo.FindProperty("runController").objectReferenceValue = null;
        interactSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildGateScene(StringBuilder log)
    {
        var path = $"{RoomsDir}/Gate.unity";
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "Gate";

        var gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GatePrefabPath);
        var gateInstance = (GameObject)PrefabUtility.InstantiatePrefab(gatePrefab, scene);
        gateInstance.name = "Gate";
        gateInstance.transform.position = Vector3.zero;

        SaveSceneAt(scene, path);
        log.AppendLine(path);
    }

    private static void BuildRoomScene(
        StringBuilder log,
        string sceneName,
        RoomType roomType,
        int interiorWidth,
        bool addLoft,
        bool landmark)
    {
        var path = $"{RoomsDir}/{sceneName}.unity";
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = sceneName;

        var root = new GameObject(sceneName);
        SceneManager.MoveGameObjectToScene(root, scene);

        var levelModule = root.AddComponent<LevelModule>();
        var room = root.AddComponent<Room>();
        room.Configure(roomType, sceneName);
        var roomModuleSo = new SerializedObject(room);
        roomModuleSo.FindProperty("levelModule").objectReferenceValue = levelModule;
        roomModuleSo.ApplyModifiedPropertiesWithoutUndo();

        var previous = CreateCouplerChild(root.transform, "PreviousRoom", CouplerLocalX(-interiorWidth));
        var next = CreateCouplerChild(root.transform, "NextRoom", CouplerLocalX(interiorWidth));
        WireLevelModule(levelModule, previous, next);

        var shell = new GameObject("Shell");
        shell.transform.SetParent(root.transform, false);
        BuildEnclosedShell(shell.transform, interiorWidth, PlayDepthZ, CeilingHeight, openWest: true, openEast: true);

        if (addLoft)
        {
            var loft = CreateProBuilderCube("Loft", shell.transform, new Vector3(0f, 2f, 0f), new Vector3(10f, 1f, 3f));
            loft.transform.localPosition = new Vector3(0f, 2.5f, 0f);
        }

        if (landmark)
        {
            CreateProBuilderCube("Landmark_Mass", shell.transform, new Vector3(5f, 1.5f, 0f), new Vector3(3f, 3f, 2f));
        }

        WireEnterTrigger(room, root.transform, interiorWidth);

        SaveSceneAt(scene, path);
        log.AppendLine(path);
    }

    private static void BuildBossScene(StringBuilder log)
    {
        var path = $"{RoomsDir}/Boss.unity";
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "Boss";

        var root = new GameObject("Boss");
        SceneManager.MoveGameObjectToScene(root, scene);

        var levelModule = root.AddComponent<LevelModule>();
        var room = root.AddComponent<Room>();
        room.Configure(RoomType.Boss, "Boss");
        var bossRoomSo = new SerializedObject(room);
        bossRoomSo.FindProperty("levelModule").objectReferenceValue = levelModule;
        bossRoomSo.ApplyModifiedPropertiesWithoutUndo();

        const int width = 24;
        var previous = CreateCouplerChild(root.transform, "PreviousRoom", CouplerLocalX(-width));
        var next = CreateCouplerChild(root.transform, "NextRoom", CouplerLocalX(width));
        WireLevelModule(levelModule, previous, next);

        var shell = new GameObject("Shell");
        shell.transform.SetParent(root.transform, false);
        BuildEnclosedShell(shell.transform, width, PlayDepthZ, CeilingHeight, openWest: true, openEast: true);

        var spawnGo = new GameObject("PlayerSpawnPoint", typeof(PlayerSpawnPoint));
        spawnGo.transform.SetParent(root.transform, false);
        spawnGo.transform.localPosition = new Vector3(-8f, 0f, 0f);

        var bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
        if (bossPrefab != null)
        {
            var boss = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab, scene);
            boss.name = "Boss";
            boss.transform.position = new Vector3(6f, 0f, 0f);
        }

        WireEnterTrigger(room, root.transform, width);

        SaveSceneAt(scene, path);
        log.AppendLine(path);
    }

    private static void UpdateEncounterChain(EncounterChainDefinition _, StringBuilder log)
    {
        var chain = AssetDatabase.LoadAssetAtPath<EncounterChainDefinition>(ChainPath);
        if (chain == null)
        {
            throw new System.InvalidOperationException($"Missing encounter chain at {ChainPath}");
        }

        var entries = new[]
        {
            new EncounterChainEntry("Hub", RoomType.Home),
            new EncounterChainEntry("Gate", RoomType.Gate),
            new EncounterChainEntry("TeachingHorde", RoomType.Horde),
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
        };

        chain.SetEntries(entries);
        EditorUtility.SetDirty(chain);
        log.AppendLine(ChainPath);
    }

    private static void UpdateBuildSettings(StringBuilder log)
    {
        var scenePaths = new[]
        {
            HubScenePath,
            GameplayScenePath,
            $"{RoomsDir}/Gate.unity",
            $"{RoomsDir}/TeachingHorde.unity",
            $"{RoomsDir}/Combat_01.unity",
            $"{RoomsDir}/Combat_02.unity",
            $"{RoomsDir}/Elite.unity",
            $"{RoomsDir}/Shop.unity",
            $"{RoomsDir}/Combat_03.unity",
            $"{RoomsDir}/Combat_04.unity",
            $"{RoomsDir}/Combat_05.unity",
            $"{RoomsDir}/Boss.unity",
        };

        EditorBuildSettings.scenes = scenePaths
            .Select(p => new EditorBuildSettingsScene(p, true))
            .ToArray();

        log.AppendLine("ProjectSettings/EditorBuildSettings.asset");
    }

    private static void BuildEnclosedShell(
        Transform parent,
        int interiorWidth,
        int playDepthZ,
        int ceilingHeight,
        bool openWest,
        bool openEast)
    {
        var halfW = interiorWidth * 0.5f;
        var outerWidth = interiorWidth + 2f;

        CreateProBuilderCube("Floor", parent, new Vector3(0f, -0.5f, 0f), new Vector3(outerWidth, 1f, playDepthZ));
        CreateProBuilderCube("Ceiling", parent, new Vector3(0f, ceilingHeight + 0.5f, 0f), new Vector3(outerWidth, 1f, playDepthZ));

        BuildEastWestWall(parent, "Wall_West", -halfW - 0.5f, playDepthZ, ceilingHeight, openWest);
        BuildEastWestWall(parent, "Wall_East", halfW + 0.5f, playDepthZ, ceilingHeight, openEast);
        CreateProBuilderCube("Wall_Back", parent, new Vector3(0f, ceilingHeight * 0.5f, playDepthZ * 0.5f + 0.5f),
            new Vector3(outerWidth, ceilingHeight + 1f, 1f));
        CreateProBuilderCube("Wall_Front", parent, new Vector3(0f, ceilingHeight * 0.5f, -playDepthZ * 0.5f - 0.5f),
            new Vector3(outerWidth, ceilingHeight + 1f, 1f));
    }

    private static void BuildEastWestWall(
        Transform parent,
        string name,
        float x,
        int playDepthZ,
        int ceilingHeight,
        bool openAperture)
    {
        if (!openAperture)
        {
            CreateProBuilderCube(name, parent, new Vector3(x, ceilingHeight * 0.5f, 0f),
                new Vector3(1f, ceilingHeight + 1f, playDepthZ));
            return;
        }

        var aboveDoorCenterY = (DoorHeight + ceilingHeight) * 0.5f + 0.5f;
        var aboveHeight = ceilingHeight - DoorHeight + 1f;
        CreateProBuilderCube($"{name}_Top", parent, new Vector3(x, aboveDoorCenterY, 0f),
            new Vector3(1f, aboveHeight, playDepthZ));

        var sillCenterY = DoorHeight * 0.5f;
        var sideDepth = (playDepthZ - DoorWidth) * 0.5f;
        var sideZ = (playDepthZ * 0.5f) - (sideDepth * 0.5f);
        CreateProBuilderCube($"{name}_SideA", parent, new Vector3(x, sillCenterY, sideZ),
            new Vector3(1f, DoorHeight, sideDepth));
        CreateProBuilderCube($"{name}_SideB", parent, new Vector3(x, sillCenterY, -sideZ),
            new Vector3(1f, DoorHeight, sideDepth));
    }

    private static GameObject CreateProBuilderCube(string name, Transform parent, Vector3 position, Vector3 size)
    {
        var mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
        var go = mesh.gameObject;
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;

        var defaultMat = BuiltinMaterials.defaultMaterial;
        if (defaultMat != null)
        {
            foreach (var face in mesh.faces)
            {
                face.material = defaultMat;
            }

            mesh.Refresh();
        }

        // ProBuilder cubes do not get colliders by default — without these the player falls through.
        var meshCollider = go.GetComponent<MeshCollider>();
        if (meshCollider == null)
        {
            meshCollider = go.AddComponent<MeshCollider>();
        }

        meshCollider.convex = false;
        meshCollider.sharedMesh = go.GetComponent<MeshFilter>() != null
            ? go.GetComponent<MeshFilter>().sharedMesh
            : null;

        return go;
    }

    private static Coupler CreateCouplerChild(Transform parent, string name, Vector3 localPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        return go.AddComponent<Coupler>();
    }

    /// <summary>
    /// Couplers sit on the outer door/wall plane (±half interior + half wall thickness)
    /// so the next module snaps flush instead of leaving a void past the aperture.
    /// </summary>
    private static Vector3 CouplerLocalX(int interiorWidth) =>
        new Vector3(Mathf.Sign(interiorWidth) * (Mathf.Abs(interiorWidth) * 0.5f + 0.5f), 0f, 0f);

    private static void WireLevelModule(LevelModule module, Coupler previous, Coupler next)
    {
        var so = new SerializedObject(module);
        so.FindProperty("previous").objectReferenceValue = previous;
        so.FindProperty("next").objectReferenceValue = next;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void WireEnterTrigger(Room room, Transform moduleRoot, int interiorWidth)
    {
        var enterGo = new GameObject("EnterTrigger");
        enterGo.transform.SetParent(moduleRoot, false);
        enterGo.transform.localPosition = new Vector3(0f, 1.5f, 0f);

        var collider = enterGo.AddComponent<BoxCollider>();
        collider.isTrigger = true;
        collider.size = new Vector3(interiorWidth * 0.6f, 3f, PlayDepthZ * 0.8f);

        var trigger = enterGo.AddComponent<Trigger>();
        var roomSo = new SerializedObject(room);
        roomSo.FindProperty("enterTrigger").objectReferenceValue = trigger;
        roomSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject InstantiatePrefab(string path, Scene scene)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            throw new System.InvalidOperationException($"Missing prefab at {path}");
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        return instance;
    }

    private static T LoadAsset<T>(string path)
        where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            throw new System.InvalidOperationException($"Missing asset {path} ({typeof(T).Name})");
        }

        return asset;
    }

    private static void CreateDirectionalLight(Scene scene)
    {
        if (Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Any(l => l.type == LightType.Directional))
        {
            return;
        }

        var lightGo = new GameObject("Directional Light");
        SceneManager.MoveGameObjectToScene(lightGo, scene);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private static void SaveSceneAt(Scene scene, string assetPath)
    {
        var dir = Path.GetDirectoryName(assetPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        EditorSceneManager.SaveScene(scene, assetPath);
    }

    private static bool ShouldRemoveHubRoot(string name)
    {
        if (name.StartsWith("FirstArena") || name.StartsWith("BossArena"))
        {
            return true;
        }

        return name is "Greybox" or "PlayerCharacter" or "DefaultVirtualCamera" or "Hub"
            or "BeginRunExit" or "BeginRunLabel" or "BeginRunExit_Visual";
    }

    private static bool IsSceneOpen(string sceneName)
    {
        for (var i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (scene.isLoaded && scene.name == sceneName)
            {
                return true;
            }
        }

        return false;
    }

    private static void WireHud(GameObject player)
    {
        if (player == null)
        {
            return;
        }

        var health = player.GetComponent<HealthBehaviour>();
        var mana = player.GetComponent<ManaBehaviour>();
        var experience = player.GetComponent<ExperienceBehaviour>();
        var ability = player.GetComponent<AbilityCasterModule>();

        foreach (var bar in Object.FindObjectsByType<HealthBar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(bar);
            so.FindProperty("entity").objectReferenceValue = health;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bar);
        }

        foreach (var bar in Object.FindObjectsByType<ManaBar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(bar);
            so.FindProperty("entity").objectReferenceValue = mana;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bar);
        }

        foreach (var bar in Object.FindObjectsByType<ExperienceBar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(bar);
            so.FindProperty("entity").objectReferenceValue = experience;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bar);
        }

        foreach (var bar in Object.FindObjectsByType<AbilityCooldownIndicator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(bar);
            so.FindProperty("entity").objectReferenceValue = ability;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bar);
        }
    }

    private static void DisablePushOfferingOnStart(GameObject uiRootGo)
    {
        var uiRoot = uiRootGo.GetComponent<UIRoot>();
        if (uiRoot == null)
        {
            return;
        }

        var so = new SerializedObject(uiRoot);
        var push = so.FindProperty("pushOfferingOnStart");
        if (push != null && push.boolValue)
        {
            push.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(uiRoot);
        }
    }
}
