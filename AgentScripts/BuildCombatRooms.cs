using System;
using System.Collections.Generic;
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

/// <summary>
/// Kitbashes five combat rooms from the Horde shells, plus a step teach in TeachingHorde.
/// unity command script run --file AgentScripts/BuildCombatRooms.cs --entry BuildCombatRooms.Build
/// </summary>
public static class BuildCombatRooms
{
    private const string RoomsDir = "Assets/Scenes/Gameplay/Rooms";
    private const string ChainPath = "Assets/Runtime/Run/Apr20 Encounter Chain.asset";
    private const string RecipePath = "Assets/Runtime/Run/Resources/DefaultRunRoomSequenceRecipe.asset";

    private const float FeatureDepth = 4f;

    public static string Build()
    {
        var log = new StringBuilder();
        RenameHordeShell("Horde_01", "Combat_01", log);
        RenameHordeShell("Horde_02", "Combat_02", log);
        RenameHordeShell("Horde_03", "Combat_03", log);
        EnsureClone("Combat_03", "Combat_04", log);
        EnsureClone("Combat_03", "Combat_05", log);

        BuildScene("TeachingHorde", "TeachingHorde", AddSteps, renameIdentity: false, log);
        BuildScene("Combat_01", "Combat_01", AddLoft, renameIdentity: true, log);
        BuildScene("Combat_02", "Combat_02", AddRamp, renameIdentity: true, log);
        BuildScene("Combat_03", "Combat_03", AddCover, renameIdentity: true, log);
        BuildScene("Combat_04", "Combat_04", AddChannel, renameIdentity: true, log);
        BuildScene("Combat_05", "Combat_05", AddIslands, renameIdentity: true, log);

        UpdateEncounterChain(log);
        UpdateRecipe(log);
        UpdateBuildSettings(log);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return log.ToString().TrimEnd();
    }

    private static void RenameHordeShell(string from, string to, StringBuilder log)
    {
        var fromPath = ScenePath(from);
        var toPath = ScenePath(to);
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(toPath) != null)
        {
            log.AppendLine($"rename skip {to} already exists");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(fromPath) == null)
        {
            throw new InvalidOperationException($"Missing {fromPath} and {toPath}.");
        }

        var error = AssetDatabase.RenameAsset(fromPath, to);
        if (!string.IsNullOrEmpty(error))
        {
            throw new InvalidOperationException($"Rename {from} -> {to} failed: {error}");
        }

        log.AppendLine($"renamed {from} -> {to}");
    }

    private static void EnsureClone(string sourceName, string destName, StringBuilder log)
    {
        var sourcePath = ScenePath(sourceName);
        var destPath = ScenePath(destName);
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(destPath) != null)
        {
            log.AppendLine($"clone skip {destName} already exists");
            return;
        }

        if (!AssetDatabase.CopyAsset(sourcePath, destPath))
        {
            throw new InvalidOperationException($"Copy {sourcePath} -> {destPath} failed.");
        }

        log.AppendLine($"cloned {sourceName} -> {destName}");
    }

    private static void BuildScene(
        string sceneName,
        string roomId,
        Action<Transform> buildFeatures,
        bool renameIdentity,
        StringBuilder log)
    {
        var path = ScenePath(sceneName);
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var room = UnityEngine.Object.FindAnyObjectByType<RoomModule>();
        if (room == null)
        {
            throw new InvalidOperationException($"{path} has no Room.");
        }

        var geometry = room.transform.Find("Geometry");
        if (geometry == null)
        {
            throw new InvalidOperationException($"{path} has no Geometry child.");
        }

        if (renameIdentity)
        {
            var director = UnityEngine.Object.FindAnyObjectByType<RoomWaveDirector>();
            SetRoomId(room, director, roomId);
        }

        var features = RebuildFeatures(geometry);
        buildFeatures(features);
        ValidateFeatures(features, sceneName, log);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, path);
        log.AppendLine($"built {path}");
    }

    private static void SetRoomId(RoomModule room, RoomWaveDirector director, string roomId)
    {
        room.gameObject.name = roomId;
        var roomSo = new SerializedObject(room);
        roomSo.FindProperty("roomId").stringValue = roomId;
        roomSo.FindProperty("roomType").enumValueIndex = (int)RoomType.Horde;
        roomSo.ApplyModifiedPropertiesWithoutUndo();

        if (director == null)
        {
            throw new InvalidOperationException($"{roomId} is missing RoomWaveDirector.");
        }

        var directorSo = new SerializedObject(director);
        directorSo.FindProperty("roomId").stringValue = roomId;
        directorSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Transform RebuildFeatures(Transform geometry)
    {
        var existing = geometry.Find("Features");
        if (existing != null)
        {
            UnityEngine.Object.DestroyImmediate(existing.gameObject);
        }

        var features = new GameObject("Features");
        features.transform.SetParent(geometry, false);
        features.transform.localPosition = Vector3.zero;
        features.transform.localRotation = Quaternion.identity;
        features.transform.localScale = Vector3.one;
        return features.transform;
    }

    private static void AddSteps(Transform features)
    {
        var steps = EmptyChild(features, "Steps");
        CreateCube("Step_A", steps, new Vector3(-18f, 0.5f, 0f), new Vector3(2f, 1f, FeatureDepth));
        CreateCube("Step_B", steps, new Vector3(-14f, 0.5f, 0f), new Vector3(2f, 1f, FeatureDepth));
        CreateCube("Step_C", steps, new Vector3(-10f, 0.5f, 0f), new Vector3(2f, 1f, FeatureDepth));
    }

    private static void AddLoft(Transform features)
    {
        CreateCube("Loft_Step", features, new Vector3(-17f, 0.5f, 0f), new Vector3(2f, 1f, FeatureDepth));
        CreateCube("Loft", features, new Vector3(-12f, 1f, 0f), new Vector3(8f, 2f, FeatureDepth));
    }

    private static void AddRamp(Transform features)
    {
        CreateRamp("Ramp", features, new Vector3(-14f, 1f, 0f));
        CreateCube("Ramp_Landing", features, new Vector3(-10f, 1f, 0f), new Vector3(4f, 2f, FeatureDepth));
    }

    private static void AddCover(Transform features)
    {
        CreateCube("Cover_A", features, new Vector3(-16f, 0.5f, 0f), new Vector3(2f, 1f, FeatureDepth));
        CreateCube("Cover_B", features, new Vector3(-12f, 0.5f, 0f), new Vector3(2f, 1f, FeatureDepth));
    }

    private static void AddChannel(Transform features)
    {
        CreateCube("Channel_West", features, new Vector3(-16f, 1.5f, 0f), new Vector3(1f, 3f, FeatureDepth));
        CreateCube("Channel_East", features, new Vector3(-12f, 1.5f, 0f), new Vector3(1f, 3f, FeatureDepth));
    }

    private static void AddIslands(Transform features)
    {
        CreateCube("Island_Low", features, new Vector3(-16f, 0.5f, 0f), new Vector3(4f, 1f, FeatureDepth));
        CreateCube("Island_High", features, new Vector3(-10f, 1f, 0f), new Vector3(4f, 2f, FeatureDepth));
    }

    private static Transform EmptyChild(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        return go.transform;
    }

    private static void CreateCube(string name, Transform parent, Vector3 position, Vector3 size)
    {
        var mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
        FinishProBuilder(mesh, name, parent, position);
    }

    /// <summary>
    /// Rise 2 over run 4, depth 4. Pivot is the bounds center. Low end is -X, high end is +X.
    /// Place at y = 1 so the slope runs from floor y = 0 up to y = 2 (~26 degrees).
    /// </summary>
    private static void CreateRamp(string name, Transform parent, Vector3 position)
    {
        var vertices = new[]
        {
            new Vector3(-2f, -1f, -2f),
            new Vector3(-2f, -1f, 2f),
            new Vector3(2f, -1f, -2f),
            new Vector3(2f, -1f, 2f),
            new Vector3(2f, 1f, -2f),
            new Vector3(2f, 1f, 2f),
        };

        var faces = new[]
        {
            new Face(Quad(vertices, 0, 1, 5, 4, new Vector3(-1f, 2f, 0f))),
            new Face(Quad(vertices, 2, 4, 5, 3, Vector3.right)),
            new Face(Quad(vertices, 0, 2, 3, 1, Vector3.down)),
            new Face(Tri(vertices, 0, 4, 2, Vector3.back)),
            new Face(Tri(vertices, 1, 3, 5, Vector3.forward)),
        };

        var mesh = ProBuilderMesh.Create(vertices, faces);
        FinishProBuilder(mesh, name, parent, position);
    }

    private static void FinishProBuilder(ProBuilderMesh mesh, string name, Transform parent, Vector3 position)
    {
        var go = mesh.gameObject;
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        var material = BuiltinMaterials.defaultMaterial;
        if (material != null)
        {
            foreach (var face in mesh.faces)
            {
                face.material = material;
            }
        }

        mesh.ToMesh();
        mesh.Refresh();

        var collider = go.GetComponent<MeshCollider>();
        if (collider == null)
        {
            collider = go.AddComponent<MeshCollider>();
        }

        collider.convex = false;
        var filter = go.GetComponent<MeshFilter>();
        collider.sharedMesh = filter != null ? filter.sharedMesh : null;
    }

    private static int[] Quad(Vector3[] vertices, int a, int b, int c, int d, Vector3 outward)
    {
        var wound = Tri(vertices, a, b, c, outward);
        if (wound[1] == b)
        {
            return new[] { a, b, c, a, c, d };
        }

        return new[] { a, c, b, a, d, c };
    }

    private static int[] Tri(Vector3[] vertices, int a, int b, int c, Vector3 outward)
    {
        var normal = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
        if (Vector3.Dot(normal, outward) < 0f)
        {
            return new[] { a, c, b };
        }

        return new[] { a, b, c };
    }

    private static void ValidateFeatures(Transform features, string sceneName, StringBuilder log)
    {
        var renderers = features.GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length == 0)
        {
            throw new InvalidOperationException($"{sceneName} Features has no meshes.");
        }

        foreach (var renderer in renderers)
        {
            var bounds = renderer.bounds;
            var collider = renderer.GetComponent<MeshCollider>();
            if (collider == null || collider.sharedMesh == null)
            {
                throw new InvalidOperationException($"{sceneName}/{renderer.name} is missing a MeshCollider.");
            }

            if (bounds.max.x >= 2f)
            {
                throw new InvalidOperationException(
                    $"{sceneName}/{renderer.name} overlaps the east spawn band (max x={bounds.max.x}).");
            }

            if (bounds.min.x < -24f)
            {
                throw new InvalidOperationException(
                    $"{sceneName}/{renderer.name} crowds the west gate (min x={bounds.min.x}).");
            }

            if (bounds.max.y > 4f)
            {
                throw new InvalidOperationException(
                    $"{sceneName}/{renderer.name} is taller than the combat band (max y={bounds.max.y}).");
            }

            if (Mathf.Abs(bounds.center.z) > 0.05f)
            {
                throw new InvalidOperationException(
                    $"{sceneName}/{renderer.name} is off the play plane (center z={bounds.center.z}).");
            }

            log.AppendLine(
                $"  {sceneName}/{renderer.transform.name} " +
                $"center=({bounds.center.x:0.##},{bounds.center.y:0.##},{bounds.center.z:0.##}) " +
                $"size=({bounds.size.x:0.##},{bounds.size.y:0.##},{bounds.size.z:0.##})");
        }
    }

    private static void UpdateEncounterChain(StringBuilder log)
    {
        var chain = AssetDatabase.LoadAssetAtPath<EncounterChainDefinition>(ChainPath);
        if (chain == null)
        {
            throw new InvalidOperationException($"Missing encounter chain at {ChainPath}");
        }

        chain.SetEntries(CombatChain());
        EditorUtility.SetDirty(chain);
        log.AppendLine($"{ChainPath} entries={chain.Count}");
    }

    private static void UpdateRecipe(StringBuilder log)
    {
        var recipe = AssetDatabase.LoadAssetAtPath<RunRoomSequenceRecipe>(RecipePath);
        if (recipe == null)
        {
            throw new InvalidOperationException($"Missing recipe at {RecipePath}");
        }

        var pools = recipe.MidRoomPools ?? Array.Empty<RunRoomTypePool>();
        var updated = new RunRoomTypePool[pools.Length];
        var replaced = false;
        for (var i = 0; i < pools.Length; i++)
        {
            if (pools[i].RoomType == RoomType.Horde)
            {
                updated[i] = new RunRoomTypePool(
                    RoomType.Horde,
                    pools[i].Weight,
                    "TeachingHorde",
                    "Combat_01",
                    "Combat_02",
                    "Combat_03",
                    "Combat_04",
                    "Combat_05");
                replaced = true;
            }
            else
            {
                updated[i] = pools[i];
            }
        }

        if (!replaced)
        {
            throw new InvalidOperationException("Recipe has no Horde pool to retarget.");
        }

        recipe.SetMidRoomPools(updated);
        EditorUtility.SetDirty(recipe);
        log.AppendLine($"{RecipePath} horde pool=TeachingHorde,Combat_01-05");
    }

    private static void UpdateBuildSettings(StringBuilder log)
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        var kept = new List<EditorBuildSettingsScene>();
        var insertedClones = false;
        foreach (var scene in scenes)
        {
            if (IsLegacyHorde(scene.path))
            {
                continue;
            }

            kept.Add(scene);
            if (scene.path == ScenePath("Combat_03") && !ContainsPath(kept, ScenePath("Combat_04")))
            {
                kept.Add(new EditorBuildSettingsScene(ScenePath("Combat_04"), true));
                kept.Add(new EditorBuildSettingsScene(ScenePath("Combat_05"), true));
                insertedClones = true;
            }
        }

        if (!insertedClones)
        {
            EnsurePath(kept, ScenePath("Combat_04"));
            EnsurePath(kept, ScenePath("Combat_05"));
        }

        foreach (var name in new[] { "Combat_01", "Combat_02", "Combat_03", "Combat_04", "Combat_05", "TeachingHorde" })
        {
            if (!ContainsPath(kept, ScenePath(name)))
            {
                throw new InvalidOperationException($"Build settings missing {ScenePath(name)}.");
            }
        }

        EditorBuildSettings.scenes = kept.ToArray();
        log.AppendLine("ProjectSettings/EditorBuildSettings.asset");
    }

    private static bool IsLegacyHorde(string path)
    {
        return path.EndsWith("/Horde_01.unity", StringComparison.Ordinal)
            || path.EndsWith("/Horde_02.unity", StringComparison.Ordinal)
            || path.EndsWith("/Horde_03.unity", StringComparison.Ordinal);
    }

    private static bool ContainsPath(List<EditorBuildSettingsScene> scenes, string path)
    {
        for (var i = 0; i < scenes.Count; i++)
        {
            if (scenes[i].path == path)
            {
                return true;
            }
        }

        return false;
    }

    private static void EnsurePath(List<EditorBuildSettingsScene> scenes, string path)
    {
        if (!ContainsPath(scenes, path))
        {
            scenes.Add(new EditorBuildSettingsScene(path, true));
        }
    }

    private static string ScenePath(string sceneName) => $"{RoomsDir}/{sceneName}.unity";

    private static EncounterChainEntry[] CombatChain()
    {
        return new[]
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
    }
}
