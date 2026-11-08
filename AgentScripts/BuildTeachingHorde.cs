using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;

/// <summary>
/// Builds the APR-11 Teaching Horde room and inserts it into the APR-20 encounter chain
/// after Gap: Gap → TeachingHorde → Horde → Elite → Shop → Horde → Boss.
/// unity command script run --file AgentScripts/BuildTeachingHorde.cs --entry BuildTeachingHorde.Build
/// </summary>
public static class BuildTeachingHorde
{
    private const float FloorThickness = 1f;
    private const float WallThickness = 1f;
    private const float PlayDepth = 4f;
    private const float CeilingHeight = 6f;
    private const float DoorWidth = 2f;
    private const float DoorHeight = 3f;
    private const float RoomWidth = 20f;

    private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";
    private const string ChainAssetPath = "Assets/Runtime/Run/Apr20 Encounter Chain.asset";
    private const string EnemyPrefabPath = "Assets/Runtime/Enemy/PatrolSlashEnemy.prefab";
    private const string TeachingScenePath = "Assets/Scenes/Run/Rooms/TeachingHorde.unity";
    private const string GapScenePath = "Assets/Scenes/Run/Rooms/GapStub.unity";
    private const string HordeScenePath = "Assets/Scenes/Run/Rooms/HordeStub.unity";
    private const string EliteScenePath = "Assets/Scenes/Run/Rooms/EliteStub.unity";
    private const string ShopScenePath = "Assets/Scenes/Run/Rooms/ShopStub.unity";
    private const string BossScenePath = "Assets/Scenes/Run/Rooms/BossStub.unity";
    private const string HubScenePath = "Assets/Scenes/Hub/Hub.unity";
    private const string RunShellScenePath = "Assets/Scenes/Run/RunShell.unity";

    private static Material s_WhiteboxMaterial;

    public static string Build()
    {
        s_WhiteboxMaterial = BuiltinMaterials.defaultMaterial;
        var signalBus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
        var enemy = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
        if (signalBus == null)
        {
            throw new System.InvalidOperationException($"Missing signal bus at {SignalBusPath}");
        }

        if (enemy == null)
        {
            throw new System.InvalidOperationException($"Missing enemy prefab at {EnemyPrefabPath}");
        }

        var teachingPath = BuildTeachingRoom(signalBus, enemy);
        var chain = UpdateEncounterChain();
        UpdateBuildSettings();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return $"Teaching room: {teachingPath}\nChain entries: {chain.Count}";
    }

    private static EncounterChainDefinition UpdateEncounterChain()
    {
        var chain = AssetDatabase.LoadAssetAtPath<EncounterChainDefinition>(ChainAssetPath);
        if (chain == null)
        {
            throw new System.InvalidOperationException($"Missing chain asset at {ChainAssetPath}");
        }

        chain.SetEntries(new[]
        {
            new EncounterChainEntry(RoomType.Gap, "GapStub"),
            new EncounterChainEntry(RoomType.Horde, TeachingWaveConfig.SceneName),
            new EncounterChainEntry(RoomType.Horde, "HordeStub"),
            new EncounterChainEntry(RoomType.Elite, "EliteStub"),
            new EncounterChainEntry(RoomType.Shop, "ShopStub"),
            new EncounterChainEntry(RoomType.Horde, "HordeStub"),
            new EncounterChainEntry(RoomType.Boss, "BossStub"),
        });
        EditorUtility.SetDirty(chain);
        return chain;
    }

    private static void UpdateBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>
        {
            new(HubScenePath, true),
            new(RunShellScenePath, true),
            new(GapScenePath, true),
            new(TeachingScenePath, true),
            new(HordeScenePath, true),
            new(EliteScenePath, true),
            new(ShopScenePath, true),
            new(BossScenePath, true),
        };

        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static string BuildTeachingRoom(ScriptableSignalBus signalBus, GameObject enemyPrefab)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var roomRoot = new GameObject("Room_TeachingHorde");
        var controller = roomRoot.AddComponent<RoomController>();

        var shell = new GameObject("Shell");
        shell.transform.SetParent(roomRoot.transform, false);
        var seals = BuildEnclosedShell(shell.transform, RoomWidth, hasEntrance: true, hasExit: true);

        var entrance = new GameObject("EntranceAnchor");
        entrance.transform.SetParent(roomRoot.transform, false);
        entrance.transform.position = new Vector3(1f, 0f, 0f);

        var exit = new GameObject("ExitAnchor");
        exit.transform.SetParent(roomRoot.transform, false);
        exit.transform.position = new Vector3(RoomWidth - 1f, 0f, 0f);

        var exitTriggerGo = new GameObject("ExitTrigger");
        exitTriggerGo.transform.SetParent(roomRoot.transform, false);
        exitTriggerGo.transform.position = new Vector3(RoomWidth + 0.5f, DoorHeight * 0.5f, 0f);
        var box = exitTriggerGo.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(1.5f, DoorHeight, DoorWidth);
        var exitTrigger = exitTriggerGo.AddComponent<RoomExitTrigger>();

        var spawnRoot = new GameObject("WaveSpawnPoints");
        spawnRoot.transform.SetParent(roomRoot.transform, false);
        var spawnPositions = new[]
        {
            new Vector3(8f, 0f, 0f),
            new Vector3(11f, 0f, 0f),
            new Vector3(14f, 0f, 0f),
        };
        var spawnPoints = new Transform[spawnPositions.Length];
        for (var i = 0; i < spawnPositions.Length; i++)
        {
            var point = new GameObject($"Spawn_{i}");
            point.transform.SetParent(spawnRoot.transform, false);
            point.transform.localPosition = spawnPositions[i];
            spawnPoints[i] = point.transform;
        }

        var directorGo = new GameObject("RoomWaveDirector", typeof(RoomWaveDirector), typeof(WaveEncounterClearTarget));
        directorGo.transform.SetParent(roomRoot.transform, false);
        var director = directorGo.GetComponent<RoomWaveDirector>();
        var waveClear = directorGo.GetComponent<WaveEncounterClearTarget>();

        var directorSo = new SerializedObject(director);
        directorSo.FindProperty("roomId").stringValue = TeachingWaveConfig.RoomId;
        directorSo.FindProperty("enemyPrefab").objectReferenceValue = enemyPrefab;
        directorSo.FindProperty("signalBus").objectReferenceValue = signalBus;
        directorSo.FindProperty("startOnEnable").boolValue = true;
        directorSo.FindProperty("endlessMode").boolValue = false;
        var wavesProp = directorSo.FindProperty("waves");
        var defaults = TeachingWaveConfig.CreateDefaultWaves();
        wavesProp.arraySize = defaults.Length;
        for (var i = 0; i < defaults.Length; i++)
        {
            wavesProp.GetArrayElementAtIndex(i).FindPropertyRelative("Count").intValue = defaults[i].Count;
            wavesProp.GetArrayElementAtIndex(i).FindPropertyRelative("DelayBeforeSpawn").floatValue =
                defaults[i].DelayBeforeSpawn;
        }

        var spawnProp = directorSo.FindProperty("spawnPoints");
        spawnProp.arraySize = spawnPoints.Length;
        for (var i = 0; i < spawnPoints.Length; i++)
        {
            spawnProp.GetArrayElementAtIndex(i).objectReferenceValue = spawnPoints[i];
        }

        directorSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(director);

        var waveClearSo = new SerializedObject(waveClear);
        waveClearSo.FindProperty("director").objectReferenceValue = director;
        waveClearSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(waveClear);

        var controllerSo = new SerializedObject(controller);
        controllerSo.FindProperty("roomType").enumValueIndex = (int)RoomType.Horde;
        controllerSo.FindProperty("entranceAnchor").objectReferenceValue = entrance.transform;
        controllerSo.FindProperty("exitAnchor").objectReferenceValue = exit.transform;
        controllerSo.FindProperty("entranceSeal").objectReferenceValue = seals.entranceSeal;
        controllerSo.FindProperty("exitSeal").objectReferenceValue = seals.exitSeal;
        controllerSo.FindProperty("exitTrigger").objectReferenceValue = exitTrigger;
        controllerSo.FindProperty("roomId").stringValue = TeachingWaveConfig.RoomId;
        controllerSo.FindProperty("signalBus").objectReferenceValue = signalBus;
        controllerSo.FindProperty("clearTargets").arraySize = 0;
        var waveTargetsProp = controllerSo.FindProperty("waveClearTargets");
        waveTargetsProp.arraySize = 1;
        waveTargetsProp.GetArrayElementAtIndex(0).objectReferenceValue = waveClear;
        controllerSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(controller);

        var brief = new GameObject("Brief_TeachingHorde");
        brief.transform.SetParent(roomRoot.transform, false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, TeachingScenePath);

        // Re-open and assert critical refs survived save (SerializedObject can silently drop SOs).
        EditorSceneManager.OpenScene(TeachingScenePath);
        var savedDirector = Object.FindFirstObjectByType<RoomWaveDirector>();
        var savedController = Object.FindFirstObjectByType<RoomController>();
        var directorBus = new SerializedObject(savedDirector).FindProperty("signalBus").objectReferenceValue;
        var controllerBus = new SerializedObject(savedController).FindProperty("signalBus").objectReferenceValue;
        if (directorBus == null || controllerBus == null)
        {
            throw new System.InvalidOperationException(
                $"TeachingHorde signal bus missing after save (director={directorBus != null}, controller={controllerBus != null}).");
        }

        return TeachingScenePath;
    }

    private struct ShellSeals
    {
        public RoomSeal entranceSeal;
        public RoomSeal exitSeal;
    }

    private static ShellSeals BuildEnclosedShell(Transform parent, float width, bool hasEntrance, bool hasExit)
    {
        CreateBox("Floor", parent, new Vector3(width * 0.5f, -FloorThickness * 0.5f, 0f), new Vector3(width, FloorThickness, PlayDepth));
        CreateBox("Ceiling", parent, new Vector3(width * 0.5f, CeilingHeight + FloorThickness * 0.5f, 0f), new Vector3(width, FloorThickness, PlayDepth));
        CreateBox("Backdrop", parent, new Vector3(width * 0.5f, CeilingHeight * 0.5f, PlayDepth * 0.5f + 0.5f), new Vector3(width, CeilingHeight, 1f));

        BuildEndWall(parent, xCenter: -WallThickness * 0.5f, hasDoor: hasEntrance, name: "Gate_Entrance");
        BuildEndWall(parent, xCenter: width + WallThickness * 0.5f, hasDoor: hasExit, name: "Gate_Exit");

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

    private static void BuildEndWall(Transform parent, float xCenter, bool hasDoor, string name)
    {
        var wallRoot = new GameObject(name);
        wallRoot.transform.SetParent(parent, false);

        if (!hasDoor)
        {
            CreateBox("Wall", wallRoot.transform, new Vector3(xCenter, CeilingHeight * 0.5f, 0f), new Vector3(WallThickness, CeilingHeight, PlayDepth));
            return;
        }

        var sideDepth = (PlayDepth - DoorWidth) * 0.5f;
        if (sideDepth >= 1f - 0.001f)
        {
            CreateBox(
                "Wall_NegZ",
                wallRoot.transform,
                new Vector3(xCenter, CeilingHeight * 0.5f, -(DoorWidth * 0.5f + sideDepth * 0.5f)),
                new Vector3(WallThickness, CeilingHeight, sideDepth));
            CreateBox(
                "Wall_PosZ",
                wallRoot.transform,
                new Vector3(xCenter, CeilingHeight * 0.5f, DoorWidth * 0.5f + sideDepth * 0.5f),
                new Vector3(WallThickness, CeilingHeight, sideDepth));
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

        var blockerMesh = CreateBox("Blocker", sealRoot.transform, position, new Vector3(WallThickness, DoorHeight, DoorWidth));
        blockerMesh.transform.SetParent(sealRoot.transform, true);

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

        if (mesh.GetComponent<MeshCollider>() == null)
        {
            var col = mesh.gameObject.AddComponent<MeshCollider>();
            col.sharedMesh = mesh.GetComponent<MeshFilter>().sharedMesh;
        }

        mesh.ToMesh();
        mesh.Refresh();
        return mesh.gameObject;
    }
}
