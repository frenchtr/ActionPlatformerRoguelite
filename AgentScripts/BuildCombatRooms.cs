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
/// Rebuilds combat, elite, and boss interiors on the kitbash shells.
/// Each room is a route: a floor fight plus a climb whose rises stay at 1 or 2.
/// unity command script run --file AgentScripts/BuildCombatRooms.cs --entry BuildCombatRooms.Build
/// </summary>
public static class BuildCombatRooms
{
    private const string RoomsDir = "Assets/Scenes/Gameplay/Rooms";
    private const string ChainPath = "Assets/Runtime/Run/Apr20 Encounter Chain.asset";
    private const string RecipePath = "Assets/Runtime/Run/Resources/DefaultRunRoomSequenceRecipe.asset";

    private const float FeatureDepth = 4f;
    private const float GateClearance = 24f;
    private const float MaxTop = 4f;
    private const float WalkUnderClearance = 3f;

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
        BuildScene("Combat_05", "Combat_05", AddStones, renameIdentity: true, log);
        BuildScene("Elite", "Elite", AddEliteBowl, renameIdentity: false, log);
        BuildScene("Boss", "Boss", AddBossAscent, renameIdentity: false, log);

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

    // TeachingHorde: a stair of rise-1, then a landing you can drop off before the wave.
    private static void AddSteps(Transform features)
    {
        var steps = EmptyChild(features, "Steps");
        Solid(steps, "Step_A", -20f, -18f, 1f);
        Solid(steps, "Step_B", -18f, -16f, 2f);
        Solid(steps, "Landing", -16f, -10f, 2f);
    }

    // Combat_01: gallery over the fight. Climb four rise-1 steps, cross, drop through the gap or take the far stair.
    private static void AddLoft(Transform features)
    {
        var gallery = EmptyChild(features, "Gallery");
        Solid(gallery, "Stair_1", -20f, -18f, 1f);
        Solid(gallery, "Stair_2", -18f, -16f, 2f);
        Solid(gallery, "Stair_3", -16f, -14f, 3f);
        Solid(gallery, "Stair_4", -14f, -12f, 4f);
        Deck(gallery, "Bridge_West", -12f, -2f, 3f, 4f);
        Deck(gallery, "Bridge_East", 0f, 8f, 3f, 4f);
        Solid(gallery, "Down_3", 8f, 10f, 3f);
        Solid(gallery, "Down_2", 10f, 12f, 2f);
        Solid(gallery, "Down_1", 12f, 14f, 1f);
        PlaceWaveSpawns(features, 16f, 18f, 20f, 22f);
    }

    // Combat_02: a street the horde can walk. Gaps are where you drop back to the floor.
    private static void AddRamp(Transform features)
    {
        var spine = EmptyChild(features, "Spine");
        CreateSlope("Spine_Up", spine, -18f, -14f, 2f);
        Solid(spine, "Street_A", -14f, -6f, 2f);
        Solid(spine, "Street_B", -4f, 4f, 2f);
        Solid(spine, "Street_C", 6f, 10f, 2f);
        CreateSlope("Spine_Down", spine, 14f, 10f, 2f);
        PlaceWaveSpawns(features, 16f, 18f, 20f, 22f);
    }

    // Combat_03: hurdles you weave, with two towers you step onto when the tops connect.
    private static void AddCover(Transform features)
    {
        var colonnade = EmptyChild(features, "Colonnade");
        Solid(colonnade, "Pier_A", -18f, -16f, 1f);
        Solid(colonnade, "Pier_B", -14f, -12f, 1f);
        Solid(colonnade, "Tower_West", -12f, -10f, 2f);
        Solid(colonnade, "Pier_C", -8f, -6f, 2f);
        Solid(colonnade, "Pier_D", -6f, -4f, 1f);
        Solid(colonnade, "Pier_E", -2f, 0f, 1f);
        Solid(colonnade, "Pier_F", 2f, 4f, 1f);
        Solid(colonnade, "Tower_East", 4f, 6f, 2f);
        Solid(colonnade, "Pier_G", 8f, 10f, 1f);
        PlaceWaveSpawns(features, 13f, 16f, 19f, 22f);
    }

    // Combat_04: floor goes through the slot. Wall-jump is the short way onto the balcony; the east stair is the long way.
    private static void AddChannel(Transform features)
    {
        var channel = EmptyChild(features, "Channel");
        Solid(channel, "Approach_Step", -16f, -14f, 1f);
        Solid(channel, "Approach_Stand", -14f, -10f, 2f);
        Solid(channel, "Wall_West", -6f, -5f, 3f);
        Solid(channel, "Wall_East", -2f, -1f, 3f);
        Deck(channel, "Balcony", -1f, 7f, 3f, 4f);
        Solid(channel, "Balcony_Down_3", 7f, 9f, 3f);
        Solid(channel, "Balcony_Down_2", 9f, 11f, 2f);
        Solid(channel, "Balcony_Down_1", 11f, 13f, 1f);
        PlaceWaveSpawns(features, 16f, 18f, 20f, 22f);
    }

    // Combat_05: pads wide enough to fight on. The crown is one rise above the pad that touches it.
    private static void AddStones(Transform features)
    {
        var stones = EmptyChild(features, "Stones");
        Solid(stones, "Stone_A", -18f, -14f, 2f);
        Solid(stones, "Stone_B", -12f, -8f, 2f);
        Solid(stones, "Crown", -8f, -4f, 3f);
        Solid(stones, "Stone_C", -2f, 2f, 2f);
        Solid(stones, "Stone_D", 4f, 10f, 1f);
        PlaceWaveSpawns(features, 13f, 16f, 19f, 22f);
    }

    // Elite: open center for the telegraph. Terraces on both sides, one extra step up.
    private static void AddEliteBowl(Transform features)
    {
        var bowl = EmptyChild(features, "Bowl");
        Solid(bowl, "Terrace_West", -18f, -8f, 2f);
        Solid(bowl, "Perch_West", -16f, -12f, 3f);
        Solid(bowl, "Step_West", -8f, -6f, 1f);
        Solid(bowl, "Step_East", 6f, 8f, 1f);
        Solid(bowl, "Terrace_East", 8f, 18f, 2f);
        Solid(bowl, "Perch_East", 12f, 16f, 3f);
    }

    // Boss: you enter on the high steps and give that up to reach the dais. Retreat is the same rise-1 stair.
    private static void AddBossAscent(Transform features)
    {
        var ascent = EmptyChild(features, "Ascent");
        Solid(ascent, "High_Step", -16f, -12f, 3f);
        Solid(ascent, "Crown", -15f, -13f, 4f);
        Solid(ascent, "Mid_Step", -12f, -8f, 2f);
        Solid(ascent, "Low_Step", -8f, -4f, 1f);
        Solid(ascent, "Dais", 10f, 20f, 1f);
        Solid(ascent, "Rear_Lip", 20f, 22f, 1f);
        PlaceBoss(features, 16f, 1f);
    }

    private static void Solid(Transform parent, string name, float x0, float x1, float top)
    {
        CreateCube(
            name,
            parent,
            new Vector3((x0 + x1) * 0.5f, top * 0.5f, 0f),
            new Vector3(x1 - x0, top, FeatureDepth));
    }

    private static void Deck(Transform parent, string name, float x0, float x1, float bottom, float top)
    {
        CreateCube(
            name,
            parent,
            new Vector3((x0 + x1) * 0.5f, (bottom + top) * 0.5f, 0f),
            new Vector3(x1 - x0, top - bottom, FeatureDepth));
    }

    private static void PlaceWaveSpawns(Transform features, params float[] xs)
    {
        var room = features.GetComponentInParent<RoomModule>();
        var director = room.GetComponentInChildren<RoomWaveDirector>(true);
        var root = director.transform.Find("WaveSpawnPoints");
        if (root == null)
        {
            throw new InvalidOperationException($"{room.name} is missing WaveSpawnPoints.");
        }

        var spawns = new List<Transform>();
        for (var i = 0; i < root.childCount; i++)
        {
            spawns.Add(root.GetChild(i));
        }

        spawns.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        if (spawns.Count != xs.Length)
        {
            throw new InvalidOperationException(
                $"{room.name} has {spawns.Count} spawn points, expected {xs.Length}.");
        }

        for (var i = 0; i < xs.Length; i++)
        {
            spawns[i].localPosition = new Vector3(xs[i], 0f, 0f);
        }
    }

    private static void PlaceBoss(Transform features, float x, float y)
    {
        var room = features.GetComponentInParent<RoomModule>();
        var boss = room.transform.Find("Boss");
        if (boss == null)
        {
            throw new InvalidOperationException("Boss room is missing the Boss actor.");
        }

        boss.localPosition = new Vector3(x, y, 0f);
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
    /// Wedge along X. <paramref name="lowX"/> is the floor end, <paramref name="highX"/> is the top end.
    /// Rise over run stays under the 60 degree stable-slope limit (2 over 4 is about 27 degrees).
    /// </summary>
    private static void CreateSlope(string name, Transform parent, float lowX, float highX, float rise)
    {
        var run = Mathf.Abs(highX - lowX);
        var halfRun = run * 0.5f;
        var halfRise = rise * 0.5f;
        var halfDepth = FeatureDepth * 0.5f;
        var lowLocal = highX > lowX ? -halfRun : halfRun;
        var highLocal = -lowLocal;
        var vertices = new[]
        {
            new Vector3(lowLocal, -halfRise, -halfDepth),
            new Vector3(lowLocal, -halfRise, halfDepth),
            new Vector3(highLocal, -halfRise, -halfDepth),
            new Vector3(highLocal, -halfRise, halfDepth),
            new Vector3(highLocal, halfRise, -halfDepth),
            new Vector3(highLocal, halfRise, halfDepth),
        };

        var slope = (highLocal - lowLocal) > 0f ? new Vector3(-1f, run / rise, 0f) : new Vector3(1f, run / rise, 0f);
        var faces = new[]
        {
            new Face(Quad(vertices, 0, 1, 5, 4, slope)),
            new Face(Quad(vertices, 2, 4, 5, 3, highLocal > 0f ? Vector3.right : Vector3.left)),
            new Face(Quad(vertices, 0, 2, 3, 1, Vector3.down)),
            new Face(Tri(vertices, 0, 4, 2, Vector3.back)),
            new Face(Tri(vertices, 1, 3, 5, Vector3.forward)),
        };

        var mesh = ProBuilderMesh.Create(vertices, faces);
        FinishProBuilder(mesh, name, parent, new Vector3((lowX + highX) * 0.5f, halfRise, 0f));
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
        if (material == null)
        {
            throw new InvalidOperationException("ProBuilder default material is missing.");
        }

        mesh.ToMesh();
        mesh.Refresh();
        var renderer = go.GetComponent<MeshRenderer>();
        if (renderer == null)
        {
            throw new InvalidOperationException($"{name} has no MeshRenderer.");
        }

        renderer.sharedMaterial = material;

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

            if (renderer.sharedMaterial != BuiltinMaterials.defaultMaterial)
            {
                throw new InvalidOperationException($"{sceneName}/{renderer.name} is missing the ProBuilder material.");
            }

            if (bounds.min.x < -GateClearance || bounds.max.x > GateClearance)
            {
                throw new InvalidOperationException(
                    $"{sceneName}/{renderer.name} crowds a gate (x {bounds.min.x:0.##}..{bounds.max.x:0.##}).");
            }

            if (bounds.max.y > MaxTop + 0.05f)
            {
                throw new InvalidOperationException(
                    $"{sceneName}/{renderer.name} is above the climb band (max y={bounds.max.y}).");
            }

            if (bounds.min.y > 0.2f && bounds.min.y < WalkUnderClearance - 0.05f)
            {
                throw new InvalidOperationException(
                    $"{sceneName}/{renderer.name} underside is a head trap (min y={bounds.min.y}).");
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

        ValidateSpawnClearance(features, renderers, sceneName);
    }

    private static void ValidateSpawnClearance(Transform features, MeshRenderer[] renderers, string sceneName)
    {
        var room = features.GetComponentInParent<RoomModule>();
        var points = room.GetComponentsInChildren<Transform>(true);
        foreach (var point in points)
        {
            if (!IsSpawnPoint(point))
            {
                continue;
            }

            var sample = point.position + new Vector3(0f, 0.2f, 0f);
            foreach (var renderer in renderers)
            {
                var bounds = renderer.bounds;
                if (bounds.Contains(sample))
                {
                    throw new InvalidOperationException(
                        $"{sceneName}/{point.name} spawns inside {renderer.name}.");
                }
            }
        }
    }

    private static bool IsSpawnPoint(Transform point)
    {
        var name = point.name;
        return name.StartsWith("Spawn_", StringComparison.Ordinal)
            || name.StartsWith("EscortSpawn", StringComparison.Ordinal)
            || name == "EliteSpawn"
            || name == "Boss";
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
        var clonesAlreadyListed = ContainsPath(scenes, ScenePath("Combat_04"));
        foreach (var scene in scenes)
        {
            if (IsLegacyHorde(scene.path))
            {
                continue;
            }

            kept.Add(scene);
            if (scene.path == ScenePath("Combat_03") && !clonesAlreadyListed && !ContainsPath(kept, ScenePath("Combat_04")))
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
