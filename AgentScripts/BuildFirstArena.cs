using System.IO;
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Arena;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds Assets/Scenes/FirstArena.unity as a flat greybox combat arena.
/// Run via: unity command script run --file AgentScripts/BuildFirstArena.cs --entry BuildFirstArena.Run
/// </summary>
public static class BuildFirstArena
{
    const string ScenePath = "Assets/Scenes/FirstArena.unity";
    const string MaterialsFolder = "Assets/Scenes/FirstArena";
    const string FloorMatPath = MaterialsFolder + "/FloorGrey.mat";
    const string WallMatPath = MaterialsFolder + "/WallGrey.mat";
    const string PlayerPrefabPath = "Assets/Runtime/PlayerCharacter/PlayerCharacter.prefab";
    const string SideViewCameraPrefabPath = "Assets/Runtime/PlayerCharacter/SideViewCamera.prefab";

    // Arena dimensions (world units). Side-view: player moves on X, camera looks along ±Z.
    const float FloorWidthX = 36f;
    const float FloorDepthZ = 14f;
    const float FloorThicknessY = 1f;
    const float WallHeight = 3f;
    const float WallThickness = 0.5f;
    const float FrontWallHeight = 0.4f;

    public static string Run()
    {
        var sb = new StringBuilder();

        EnsureFolder(MaterialsFolder);
        var floorMat = EnsureGreyMaterial(FloorMatPath, new Color(0.45f, 0.45f, 0.48f, 1f), sb);
        var wallMat = EnsureGreyMaterial(WallMatPath, new Color(0.28f, 0.28f, 0.30f, 1f), sb);

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        ClearSceneRoots(scene);

        var geometry = new GameObject("ArenaGeometry");
        Undo.RegisterCreatedObjectUndo(geometry, "Create ArenaGeometry");

        // Floor top surface at Y=0.
        var floor = CreateBox(
            "Floor",
            new Vector3(0f, -FloorThicknessY * 0.5f, 0f),
            new Vector3(FloorWidthX, FloorThicknessY, FloorDepthZ),
            floorMat,
            geometry.transform);
        sb.AppendLine($"Floor pos={floor.transform.position} scale={floor.transform.localScale}");

        float halfX = FloorWidthX * 0.5f;
        float halfZ = FloorDepthZ * 0.5f;
        float wallCenterY = WallHeight * 0.5f;
        float wallZ = FloorDepthZ;

        // Left / right / back walls keep the player on the floor. Front is a low curb for the camera.
        CreateBox(
            "Wall_Left",
            new Vector3(-(halfX + WallThickness * 0.5f), wallCenterY, 0f),
            new Vector3(WallThickness, WallHeight, wallZ),
            wallMat,
            geometry.transform);
        CreateBox(
            "Wall_Right",
            new Vector3(halfX + WallThickness * 0.5f, wallCenterY, 0f),
            new Vector3(WallThickness, WallHeight, wallZ),
            wallMat,
            geometry.transform);
        CreateBox(
            "Wall_Back",
            new Vector3(0f, wallCenterY, halfZ + WallThickness * 0.5f),
            new Vector3(FloorWidthX + WallThickness * 2f, WallHeight, WallThickness),
            wallMat,
            geometry.transform);
        CreateBox(
            "Wall_FrontLow",
            new Vector3(0f, FrontWallHeight * 0.5f, -(halfZ + WallThickness * 0.5f)),
            new Vector3(FloorWidthX + WallThickness * 2f, FrontWallHeight, WallThickness),
            wallMat,
            geometry.transform);

        // Center-left spawn on the floor surface.
        var spawn = new GameObject("PlayerSpawnPoint");
        Undo.RegisterCreatedObjectUndo(spawn, "Create PlayerSpawnPoint");
        spawn.transform.position = new Vector3(-9f, 0f, 0f);
        spawn.AddComponent<PlayerSpawnPoint>();
        sb.AppendLine($"PlayerSpawnPoint pos={spawn.transform.position}");

        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (playerPrefab == null)
            throw new System.InvalidOperationException("Missing prefab: " + PlayerPrefabPath);
        var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
        Undo.RegisterCreatedObjectUndo(player, "Instantiate PlayerCharacter");
        player.name = "PlayerCharacter";
        player.transform.SetPositionAndRotation(spawn.transform.position, Quaternion.identity);
        sb.AppendLine($"PlayerCharacter pos={player.transform.position}");

        var cameraPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SideViewCameraPrefabPath);
        if (cameraPrefab == null)
            throw new System.InvalidOperationException("Missing prefab: " + SideViewCameraPrefabPath);
        var sideView = (GameObject)PrefabUtility.InstantiatePrefab(cameraPrefab, scene);
        Undo.RegisterCreatedObjectUndo(sideView, "Instantiate SideViewCamera");
        sideView.name = "SideViewCamera";
        sideView.tag = "MainCamera";
        // Place near spawn so Scene View / first frame looks into the arena.
        sideView.transform.SetPositionAndRotation(
            spawn.transform.position + new Vector3(0f, 1f, -10f),
            Quaternion.identity);
        sb.AppendLine($"SideViewCamera pos={sideView.transform.position}");

        // Also expose a Main Camera alias object only if SideViewCamera does not already
        // carry the Camera + Brain (the prefab does). Rename for Prototype-like clarity
        // while keeping SideViewCamera identity in the hierarchy via child CM SideView.
        // Deliverable wants Main Camera present: rename root to Main Camera and keep
        // SideViewCamera script on the CM child from the prefab.
        sideView.name = "Main Camera";
        sb.AppendLine("Renamed SideViewCamera root to Main Camera (prefab instance).");

        var lightGo = new GameObject("Directional Light");
        Undo.RegisterCreatedObjectUndo(lightGo, "Create Directional Light");
        lightGo.transform.SetPositionAndRotation(new Vector3(0f, 8f, -4f), Quaternion.Euler(50f, -30f, 0f));
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.96f, 0.90f, 1f);
        light.intensity = 1.15f;
        light.shadows = LightShadows.Soft;
        // URP additional light data is added automatically by RequireComponent / pipeline.
        sb.AppendLine($"Directional Light rot={lightGo.transform.eulerAngles} intensity={light.intensity}");

        var waveSpawn = new GameObject("WaveSpawn");
        Undo.RegisterCreatedObjectUndo(waveSpawn, "Create WaveSpawn");
        waveSpawn.transform.position = new Vector3(8f, 0f, 0f);

        var arenaBounds = new GameObject("ArenaBounds");
        Undo.RegisterCreatedObjectUndo(arenaBounds, "Create ArenaBounds");
        arenaBounds.transform.position = Vector3.zero;

        var mainCanvas = new GameObject("MainCanvas");
        Undo.RegisterCreatedObjectUndo(mainCanvas, "Create MainCanvas");
        mainCanvas.transform.position = Vector3.zero;

        EditorSceneManager.MarkSceneDirty(scene);
        var saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        sb.AppendLine($"Saved={saved} path={ScenePath}");
        sb.AppendLine("Hierarchy roots:");
        foreach (var root in scene.GetRootGameObjects())
            sb.AppendLine(" - " + root.name);

        return sb.ToString();
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
            return;

        var parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
        var name = Path.GetFileName(folder);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent ?? "Assets", name);
    }

    static Material EnsureGreyMaterial(string path, Color color, StringBuilder sb)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            existing.color = color;
            if (existing.HasProperty("_BaseColor"))
                existing.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(existing);
            sb.AppendLine($"Updated material {path}");
            return existing;
        }

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("URP/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader == null)
            throw new System.InvalidOperationException("No Lit/Standard shader found for greybox materials.");

        var mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(path), color = color };
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", 0.15f);
        AssetDatabase.CreateAsset(mat, path);
        sb.AppendLine($"Created material {path} shader={shader.name}");
        return mat;
    }

    static void ClearSceneRoots(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
            Undo.DestroyObjectImmediate(root);
    }

    static GameObject CreateBox(string name, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.name = name;
        go.transform.SetParent(parent, true);
        go.transform.SetPositionAndRotation(position, Quaternion.identity);
        go.transform.localScale = scale;

        var renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null && material != null)
            renderer.sharedMaterial = material;

        // CreatePrimitive already adds a BoxCollider; MeshCollider is also fine for greybox.
        // Prefer MeshCollider as requested for collision-correct flat arena.
        var box = go.GetComponent<BoxCollider>();
        if (box != null)
            Object.DestroyImmediate(box);
        var meshCollider = go.GetComponent<MeshCollider>();
        if (meshCollider == null)
            meshCollider = go.AddComponent<MeshCollider>();
        meshCollider.convex = false;

        return go;
    }
}
