using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Reworks footpaths so segments snap at ±HalfWidth:
// - Gate: continuous path edge → doors → edge
// - Outdoor arena: stubs only from each gate to its segment edge (no mid-floor runway)
public static class ApplySegmentEdgePaths
{
    const float PathZ = 1.25f;
    const float Step = 2.5f;
    const float EdgePad = 1f;
    const float StubInward = 5f;

    public static string All()
    {
        var report = new StringBuilder();
        report.AppendLine(FixArena());
        report.AppendLine(FixGate());
        return report.ToString();
    }

    static string FixArena()
    {
        const string scenePath = "Assets/Scenes/SyntyKitbash/EnchantedForestOutdoorArena.unity";
        const float halfWidth = 72f;
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var root = GameObject.Find("EnchantedForestOutdoorArena");
        if (root == null)
        {
            return "arena: missing root";
        }

        ClearNamed(root.transform, "ThroughPath");
        ClearNamed(root.transform, "EdgePaths");
        RemoveTrackFootpaths(root.transform, halfWidth);

        var edgePaths = new GameObject("EdgePaths");
        edgePaths.transform.SetParent(root.transform, false);
        var missing = new List<string>();
        var tiles = PlaceExitStubs(edgePaths.transform, halfWidth, missing);
        EnsureSnapMarkers(root.transform, halfWidth);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "arena: stubs=" + tiles
            + " snap=±" + halfWidth
            + (missing.Count == 0 ? "" : " missing=" + string.Join(",", missing));
    }

    static string FixGate()
    {
        const string scenePath = "Assets/Scenes/SyntyKitbash/EnchantedForestGate.unity";
        const float halfWidth = 14f;
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var root = GameObject.Find("EnchantedForestGate");
        if (root == null)
        {
            return "gate: missing root";
        }

        ClearNamed(root.transform, "ThroughPath");
        ClearNamed(root.transform, "EdgePaths");
        RemoveTrackFootpaths(root.transform, halfWidth);

        var through = new GameObject("ThroughPath");
        through.transform.SetParent(root.transform, false);
        var missing = new List<string>();
        var tiles = PlaceThrough(through.transform, halfWidth, missing);
        EnsureSnapMarkers(root.transform, halfWidth);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "gate: through=" + tiles
            + " snap=±" + halfWidth
            + (missing.Count == 0 ? "" : " missing=" + string.Join(",", missing));
    }

    static void ClearNamed(Transform root, string childName)
    {
        var existing = root.Find(childName);
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
        }
    }

    static void EnsureSnapMarkers(Transform root, float halfWidth)
    {
        ClearNamed(root, "SnapWest");
        ClearNamed(root, "SnapEast");
        var west = new GameObject("SnapWest");
        west.transform.SetParent(root, false);
        west.transform.position = new Vector3(-halfWidth, 0f, 0f);
        var east = new GameObject("SnapEast");
        east.transform.SetParent(root, false);
        east.transform.position = new Vector3(halfWidth, 0f, 0f);
    }

    static int PlaceThrough(Transform parent, float halfWidth, List<string> missing)
    {
        return PlaceRange(parent, -halfWidth - EdgePad, halfWidth + EdgePad, missing);
    }

    static int PlaceExitStubs(Transform parent, float halfWidth, List<string> missing)
    {
        var count = 0;
        count += PlaceRange(parent, -halfWidth - EdgePad, -halfWidth + StubInward, missing);
        count += PlaceRange(parent, halfWidth - StubInward, halfWidth + EdgePad, missing);
        return count;
    }

    static int PlaceRange(Transform parent, float xMin, float xMax, List<string> missing)
    {
        var placed = 0;
        var index = Mathf.RoundToInt(xMin / Step);
        for (var x = xMin; x <= xMax + 0.01f; x += Step)
        {
            var name = Mathf.Abs(index) % 2 == 0 ? "SM_Env_Footpath_01" : "SM_Env_Footpath_02";
            var instance = PlaceFootpath(name, new Vector3(x, 0f, PathZ), parent);
            if (instance == null)
            {
                missing.Add(name + "@" + x.ToString("F1"));
            }
            else
            {
                placed++;
            }

            index++;
        }

        return placed;
    }

    static void RemoveTrackFootpaths(Transform searchRoot, float halfWidth)
    {
        var toRemove = new List<GameObject>();
        foreach (var transform in searchRoot.GetComponentsInChildren<Transform>(true))
        {
            if (!transform.name.StartsWith("SM_Env_Footpath"))
            {
                continue;
            }

            var x = transform.position.x;
            if (x < -halfWidth - EdgePad - 1f || x > halfWidth + EdgePad + 1f)
            {
                continue;
            }

            if (Mathf.Abs(transform.position.z - PathZ) > 1.25f && Mathf.Abs(transform.position.z - 1.05f) > 0.4f)
            {
                continue;
            }

            toRemove.Add(transform.gameObject);
        }

        foreach (var go in toRemove)
        {
            Object.DestroyImmediate(go);
        }
    }

    static GameObject PlaceFootpath(string name, Vector3 position, Transform parent)
    {
        string path = null;
        foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab"))
        {
            var candidate = AssetDatabase.GUIDToAssetPath(guid);
            if (candidate.EndsWith("/" + name + ".prefab") && candidate.Contains("PolygonElvenRealm"))
            {
                path = candidate;
                break;
            }
        }

        if (path == null)
        {
            return null;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.SetParent(parent, false);
        instance.transform.SetPositionAndRotation(position, Quaternion.identity);
        return instance;
    }
}
