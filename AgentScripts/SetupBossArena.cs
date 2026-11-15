using System.IO;
using System.Linq;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Arena;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds BossArenaLevel + Boss prefab, boss offering pool, and wires Run.unity for APR-22.
/// </summary>
public static class SetupBossArena
{
    private const string ArenaDir = "Assets/Runtime/Arena";
    private const string BossDir = "Assets/Runtime/Boss";
    private const string OfferingsDir = "Assets/Runtime/Offerings";
    private const string ArenaPrefabPath = ArenaDir + "/BossArenaLevel.prefab";
    private const string BossPrefabPath = BossDir + "/Boss.prefab";
    private const string BossPoolPath = OfferingsDir + "/Boss Offering Pool.asset";
    private const string BossMatPath = BossDir + "/Boss.mat";
    private const string TelegraphMatPath = BossDir + "/BossTelegraph.mat";
    private const string FloorMatPath = "Assets/Scenes/Greybox/Floor.mat";
    private const string WallMatPath = "Assets/Scenes/Greybox/Wall.mat";
    private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";
    private const string RunScenePath = "Assets/Scenes/Run.unity";

    public static string Run()
    {
        EnsureFolders();
        var pool = EnsureBossOfferingPool();
        var bossMat = EnsureMaterial(BossMatPath, new Color(0.55f, 0.18f, 0.22f, 1f));
        var telegraphMat = EnsureMaterial(TelegraphMatPath, new Color(1f, 0.85f, 0.15f, 0.45f));
        var arena = BuildArenaPrefab();
        var boss = BuildBossPrefab(bossMat, telegraphMat);
        WireRunScene(arena, boss, pool);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return $"Created {ArenaPrefabPath}, {BossPrefabPath}, {BossPoolPath}; wired Run scene.";
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(BossDir))
        {
            AssetDatabase.CreateFolder("Assets/Runtime", "Boss");
        }
    }

    private static OfferingPool EnsureBossOfferingPool()
    {
        var existing = AssetDatabase.LoadAssetAtPath<OfferingPool>(BossPoolPath);
        if (existing != null)
        {
            return existing;
        }

        var prototype = AssetDatabase.LoadAssetAtPath<OfferingPool>(
            OfferingsDir + "/Prototype Offering Pool.asset");
        var pool = ScriptableObject.CreateInstance<OfferingPool>();
        if (prototype != null)
        {
            var soProto = new SerializedObject(prototype);
            var offerings = soProto.FindProperty("offerings");
            var so = new SerializedObject(pool);
            var dest = so.FindProperty("offerings");
            dest.arraySize = offerings.arraySize;
            for (var i = 0; i < offerings.arraySize; i++)
            {
                dest.GetArrayElementAtIndex(i).objectReferenceValue =
                    offerings.GetArrayElementAtIndex(i).objectReferenceValue;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        AssetDatabase.CreateAsset(pool, BossPoolPath);
        return pool;
    }

    private static Material EnsureMaterial(string path, Color color)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null)
        {
            return mat;
        }

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        mat = new Material(shader) { color = color };
        if (mat.HasProperty("_BaseColor"))
        {
            mat.SetColor("_BaseColor", color);
        }

        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static GameObject BuildArenaPrefab()
    {
        var floorMat = AssetDatabase.LoadAssetAtPath<Material>(FloorMatPath);
        var wallMat = AssetDatabase.LoadAssetAtPath<Material>(WallMatPath);
        if (floorMat == null || wallMat == null)
        {
            throw new System.InvalidOperationException("Greybox Floor/Wall materials missing.");
        }

        // Brief: gear-check climax; boss; flat enclosed, readable telegraphs, no roof escape.
        // Prefer ceiling height 6 (floor top y=0 → ceiling underside y=6).
        var root = new GameObject("BossArenaLevel");
        var geometry = new GameObject("ArenaGeometry");
        geometry.transform.SetParent(root.transform, false);

        // Wider than FirstArena (40 vs 36) for charge readability.
        CreateBox(geometry.transform, "Floor", new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 14f), floorMat);
        CreateBox(geometry.transform, "Wall_Left", new Vector3(-20.25f, 3f, 0f), new Vector3(0.5f, 6f, 14f), wallMat);
        CreateBox(geometry.transform, "Wall_Right", new Vector3(20.25f, 3f, 0f), new Vector3(0.5f, 6f, 14f), wallMat);
        CreateBox(geometry.transform, "Wall_Back", new Vector3(0f, 3f, 7.25f), new Vector3(41f, 6f, 0.5f), wallMat);
        CreateBox(geometry.transform, "Wall_FrontLow", new Vector3(0f, 0.2f, -7.25f), new Vector3(41f, 0.4f, 0.5f), wallMat);
        CreateBox(geometry.transform, "Ceiling", new Vector3(0f, 6.5f, 0f), new Vector3(41f, 1f, 14f), wallMat);

        var spawn = new GameObject("PlayerSpawnPoint", typeof(PlayerSpawnPoint));
        spawn.transform.SetParent(root.transform, false);
        spawn.transform.localPosition = new Vector3(-12f, 0f, 0f);

        var bossSpawn = new GameObject("BossSpawn");
        bossSpawn.transform.SetParent(root.transform, false);
        bossSpawn.transform.localPosition = new Vector3(6f, 0f, 0f);

        var bounds = new GameObject("ArenaBounds");
        bounds.transform.SetParent(root.transform, false);

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, ArenaPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject BuildBossPrefab(Material bossMat, Material telegraphMat)
    {
        var signalBus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
        if (signalBus == null)
        {
            // Fallback search
            var guids = AssetDatabase.FindAssets("t:ScriptableSignalBus");
            if (guids.Length > 0)
            {
                signalBus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(
                    AssetDatabase.GUIDToAssetPath(guids[0]));
            }
        }

        var root = new GameObject("Boss");
        root.AddComponent<CapsuleCollider>();
        var capsule = root.GetComponent<CapsuleCollider>();
        capsule.height = 2.4f;
        capsule.radius = 0.7f;
        capsule.center = new Vector3(0f, 1.2f, 0f);

        var health = root.AddComponent<HealthBehaviour>();
        var healthSo = new SerializedObject(health);
        healthSo.FindProperty("baseMaximum").floatValue = 180f;
        healthSo.FindProperty("signalBus").objectReferenceValue = signalBus;
        healthSo.ApplyModifiedPropertiesWithoutUndo();

        root.AddComponent<BossMarker>();

        var killable = root.AddComponent<KillableBehaviour>();
        var killSo = new SerializedObject(killable);
        killSo.FindProperty("destroyOnKill").boolValue = true;
        killSo.FindProperty("signalBus").objectReferenceValue = signalBus;
        killSo.ApplyModifiedPropertiesWithoutUndo();

        var gfx = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        gfx.name = "GFX";
        gfx.transform.SetParent(root.transform, false);
        gfx.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        gfx.transform.localScale = new Vector3(1.4f, 1.2f, 1.4f);
        Object.DestroyImmediate(gfx.GetComponent<Collider>());
        gfx.GetComponent<MeshRenderer>().sharedMaterial = bossMat;

        var telegraphGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        telegraphGo.name = "TelegraphVisual";
        telegraphGo.transform.SetParent(root.transform, false);
        telegraphGo.transform.localPosition = Vector3.zero;
        Object.DestroyImmediate(telegraphGo.GetComponent<Collider>());
        var telegraphRenderer = telegraphGo.GetComponent<MeshRenderer>();
        telegraphRenderer.sharedMaterial = telegraphMat;
        telegraphGo.SetActive(false);

        var telegraph = root.AddComponent<BossTelegraph>();
        var telegraphSo = new SerializedObject(telegraph);
        telegraphSo.FindProperty("visual").objectReferenceValue = telegraphGo.transform;
        telegraphSo.FindProperty("visualRenderer").objectReferenceValue = telegraphRenderer;
        telegraphSo.ApplyModifiedPropertiesWithoutUndo();

        var flash = root.AddComponent<BossHitFlash>();
        var flashSo = new SerializedObject(flash);
        flashSo.FindProperty("healthBehaviour").objectReferenceValue = health;
        flashSo.FindProperty("signalBus").objectReferenceValue = signalBus;
        flashSo.FindProperty("renderers").arraySize = 1;
        flashSo.FindProperty("renderers").GetArrayElementAtIndex(0).objectReferenceValue =
            gfx.GetComponent<MeshRenderer>();
        flashSo.ApplyModifiedPropertiesWithoutUndo();

        root.AddComponent<BossContactDamage>();

        var controller = root.AddComponent<BossController>();
        var controllerSo = new SerializedObject(controller);
        controllerSo.FindProperty("facingVisual").objectReferenceValue = gfx.transform;
        controllerSo.FindProperty("telegraph").objectReferenceValue = telegraph;
        controllerSo.FindProperty("selfHealth").objectReferenceValue = health;
        controllerSo.FindProperty("killable").objectReferenceValue = killable;
        controllerSo.ApplyModifiedPropertiesWithoutUndo();

        root.AddComponent<BossEncounterActivator>();

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, BossPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void WireRunScene(GameObject arenaPrefab, GameObject bossPrefab, OfferingPool bossPool)
    {
        var scene = EditorSceneManager.OpenScene(RunScenePath, OpenSceneMode.Single);

        foreach (var root in scene.GetRootGameObjects().ToArray())
        {
            if (root.name is "FirstArenaLevel" or "BossArenaLevel" or "BossDummy" or "Boss")
            {
                Object.DestroyImmediate(root);
            }
        }

        // Prefab instances may keep original names after Destroy of roots above;
        // also strip orphaned BossDummy PrefabInstances.
        foreach (var root in scene.GetRootGameObjects().ToArray())
        {
            if (root.name.Contains("BossDummy") || root.name.Contains("FirstArena"))
            {
                Object.DestroyImmediate(root);
            }
        }

        var level = (GameObject)PrefabUtility.InstantiatePrefab(arenaPrefab, scene);
        level.name = "BossArenaLevel";
        level.transform.SetAsFirstSibling();

        var bossSpawn = level.transform.Find("BossSpawn");
        var boss = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab, scene);
        boss.name = "Boss";
        if (bossSpawn != null)
        {
            boss.transform.position = bossSpawn.position;
        }
        else
        {
            boss.transform.position = new Vector3(6f, 0f, 0f);
        }

        var spawn = level.GetComponentInChildren<PlayerSpawnPoint>(true);
        var player = GameObject.Find("PlayerCharacter");
        if (player != null && spawn != null)
        {
            player.transform.position = spawn.transform.position;
            player.transform.rotation = spawn.transform.rotation;
            EditorUtility.SetDirty(player);
        }

        var vcam = Object.FindFirstObjectByType<Unity.Cinemachine.CinemachineCamera>();
        if (vcam != null && player != null)
        {
            vcam.Follow = player.transform;
            EditorUtility.SetDirty(vcam);
        }

        var tracker = Object.FindFirstObjectByType<RunEndTrackerBehaviour>();
        var uiRoot = Object.FindFirstObjectByType<UIRoot>();
        var clearGo = GameObject.Find("BossClearFlow");
        if (clearGo == null)
        {
            clearGo = new GameObject("BossClearFlow");
            SceneManager.MoveGameObjectToScene(clearGo, scene);
        }

        var clear = clearGo.GetComponent<BossClearFlowBehaviour>();
        if (clear == null)
        {
            clear = clearGo.AddComponent<BossClearFlowBehaviour>();
        }

        var signalBus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
        if (signalBus == null)
        {
            var guids = AssetDatabase.FindAssets("t:ScriptableSignalBus");
            if (guids.Length > 0)
            {
                signalBus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(
                    AssetDatabase.GUIDToAssetPath(guids[0]));
            }
        }

        var clearSo = new SerializedObject(clear);
        clearSo.FindProperty("signalBus").objectReferenceValue = signalBus;
        clearSo.FindProperty("runEndTracker").objectReferenceValue = tracker;
        clearSo.FindProperty("uiRoot").objectReferenceValue = uiRoot;
        clearSo.ApplyModifiedPropertiesWithoutUndo();

        var offeringScreen = Object.FindFirstObjectByType<OfferingScreen>(FindObjectsInactive.Include);
        if (offeringScreen != null)
        {
            var offeringSo = new SerializedObject(offeringScreen);
            offeringSo.FindProperty("bossRewardPool").objectReferenceValue = bossPool;
            if (player != null)
            {
                var health = player.GetComponent<HealthBehaviour>();
                offeringSo.FindProperty("recipient").objectReferenceValue = health;
            }

            offeringSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(offeringScreen);
            PrefabUtility.RecordPrefabInstancePropertyModifications(offeringScreen);
        }
        else
        {
            Debug.LogWarning("[SetupBossArena] OfferingScreen not found (including inactive).");
        }

        if (uiRoot != null)
        {
            var uiSo = new SerializedObject(uiRoot);
            var push = uiSo.FindProperty("pushOfferingOnStart");
            if (push != null && push.boolValue)
            {
                push.boolValue = false;
                uiSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(uiRoot);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void CreateBox(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = localScale;

        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;

        var box = go.GetComponent<BoxCollider>();
        if (box != null)
        {
            Object.DestroyImmediate(box);
        }

        if (go.GetComponent<MeshCollider>() == null)
        {
            go.AddComponent<MeshCollider>();
        }
    }
}
