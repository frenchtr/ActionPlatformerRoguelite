using System.IO;
using System.Linq;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Arena;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.AbilityCooldown;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HealthBar;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ManaBar;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Prefabs FirstArena level geometry into Assets/Runtime/Arena/FirstArenaLevel.prefab,
/// replaces Run's loose greybox with that prefab, wires HUD, then deletes FirstArena scene.
/// </summary>
public static class MigrateFirstArenaIntoRun
{
    private const string PrefabDir = "Assets/Runtime/Arena";
    private const string PrefabPath = PrefabDir + "/FirstArenaLevel.prefab";
    private const string FloorMatPath = "Assets/Scenes/Greybox/Floor.mat";
    private const string WallMatPath = "Assets/Scenes/Greybox/Wall.mat";
    private const string RunScenePath = "Assets/Scenes/Run.unity";
    private const string FirstArenaScenePath = "Assets/Scenes/FirstArena.unity";
    private const string FirstArenaFolder = "Assets/Scenes/FirstArena";

    public static string Run()
    {
        EnsureFolders();
        var prefab = BuildLevelPrefab();
        RebuildRunScene(prefab);
        CleanupFirstArenaAssets();
        UpdateBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return $"Created {PrefabPath}, migrated into Run, removed FirstArena scene/assets.";
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(PrefabDir))
        {
            AssetDatabase.CreateFolder("Assets/Runtime", "Arena");
        }
    }

    private static GameObject BuildLevelPrefab()
    {
        var floorMat = AssetDatabase.LoadAssetAtPath<Material>(FloorMatPath);
        var wallMat = AssetDatabase.LoadAssetAtPath<Material>(WallMatPath);
        if (floorMat == null || wallMat == null)
        {
            throw new System.InvalidOperationException("Greybox Floor/Wall materials missing.");
        }

        var root = new GameObject("FirstArenaLevel");

        var geometry = new GameObject("ArenaGeometry");
        geometry.transform.SetParent(root.transform, false);

        CreateBox(geometry.transform, "Floor", new Vector3(0f, -0.5f, 0f), new Vector3(36f, 1f, 14f), floorMat);
        CreateBox(geometry.transform, "Wall_Left", new Vector3(-18.25f, 1.5f, 0f), new Vector3(0.5f, 3f, 14f), wallMat);
        CreateBox(geometry.transform, "Wall_Right", new Vector3(18.25f, 1.5f, 0f), new Vector3(0.5f, 3f, 14f), wallMat);
        CreateBox(geometry.transform, "Wall_Back", new Vector3(0f, 1.5f, 7.25f), new Vector3(37f, 3f, 0.5f), wallMat);
        CreateBox(geometry.transform, "Wall_FrontLow", new Vector3(0f, 0.2f, -7.25f), new Vector3(37f, 0.4f, 0.5f), wallMat);

        var spawn = new GameObject("PlayerSpawnPoint", typeof(PlayerSpawnPoint));
        spawn.transform.SetParent(root.transform, false);
        spawn.transform.localPosition = new Vector3(-9f, 0f, 0f);

        var wave = new GameObject("WaveSpawn");
        wave.transform.SetParent(root.transform, false);
        wave.transform.localPosition = new Vector3(8f, 0f, 0f);

        var bounds = new GameObject("ArenaBounds");
        bounds.transform.SetParent(root.transform, false);
        bounds.transform.localPosition = Vector3.zero;

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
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

        // Prefer MeshCollider to match FirstArena collision behavior.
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

    private static void RebuildRunScene(GameObject levelPrefab)
    {
        var scene = EditorSceneManager.OpenScene(RunScenePath, OpenSceneMode.Single);

        // Remove old loose greybox + spawn marker.
        string[] removeExact =
        {
            "Floor", "Wall_Left", "Wall_Right", "Wall_Back", "Wall_Front", "PlayerSpawn",
            "FirstArenaLevel", "ArenaGeometry",
        };
        foreach (var root in scene.GetRootGameObjects().ToArray())
        {
            if (removeExact.Contains(root.name))
            {
                Object.DestroyImmediate(root);
            }
        }

        var level = (GameObject)PrefabUtility.InstantiatePrefab(levelPrefab, scene);
        level.name = "FirstArenaLevel";
        level.transform.SetAsFirstSibling();

        var spawn = level.GetComponentInChildren<PlayerSpawnPoint>(true);
        var player = GameObject.Find("PlayerCharacter");
        if (player != null && spawn != null)
        {
            player.transform.position = spawn.transform.position;
            player.transform.rotation = spawn.transform.rotation;
            EditorUtility.SetDirty(player);
        }

        // Ensure follow cam tracks player.
        var vcam = Object.FindFirstObjectByType<Unity.Cinemachine.CinemachineCamera>();
        if (vcam != null && player != null)
        {
            vcam.Follow = player.transform;
            EditorUtility.SetDirty(vcam);
        }

        WireHud(player);
        DisablePushOfferingOnStart();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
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
        var ability = player.GetComponent<SignatureAbilityBehaviour>();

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

    private static void DisablePushOfferingOnStart()
    {
        var uiRoot = Object.FindFirstObjectByType<UIRoot>();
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

    private static void CleanupFirstArenaAssets()
    {
        if (File.Exists(FirstArenaScenePath))
        {
            AssetDatabase.DeleteAsset(FirstArenaScenePath);
        }

        if (AssetDatabase.IsValidFolder(FirstArenaFolder))
        {
            AssetDatabase.DeleteAsset(FirstArenaFolder);
        }
    }

    private static void UpdateBuildSettings()
    {
        var hub = "Assets/Scenes/Hub/Hub.unity";
        var run = RunScenePath;
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(hub, true),
            new EditorBuildSettingsScene(run, true),
        };
    }
}
