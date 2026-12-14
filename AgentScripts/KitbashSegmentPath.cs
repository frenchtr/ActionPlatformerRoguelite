using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Shared door-track footpath helpers for Synty kitbash segments.
// Snap plane is local x = ±halfWidth on y=0 / z≈0. Path tiles must reach that plane
// so abutting segments (e.g. Arena east ↔ Gate west) meet seamlessly.
public static class KitbashSegmentPath
{
    public const float PathZ = 1.25f;
    public const float Step = 2.5f;
    // Path overhang past the gate/snap plane so overlapped edges hide the seam.
    public const float EdgePad = 1f;
    // How far inward from the gate the stub continues before fading into the room.
    public const float StubInward = 5f;

    public static void ClearNamed(Transform root, string childName)
    {
        var existing = root.Find(childName);
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
        }
    }

    public static void EnsureSnapMarkers(Transform root, float halfWidth)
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

    // Full connector: west snap edge → through both exits → east snap edge.
    public static int PlaceThrough(Transform parent, float halfWidth, List<string> missing)
    {
        return PlaceRange(parent, -halfWidth - EdgePad, halfWidth + EdgePad, missing);
    }

    // Exit stubs only: gate ↔ segment edge (plus a short fade into the room).
    public static int PlaceExitStubs(Transform parent, float halfWidth, List<string> missing)
    {
        var count = 0;
        count += PlaceRange(parent, -halfWidth - EdgePad, -halfWidth + StubInward, missing);
        count += PlaceRange(parent, halfWidth - StubInward, halfWidth + EdgePad, missing);
        return count;
    }

    public static int PlaceRange(Transform parent, float xMin, float xMax, List<string> missing)
    {
        var placed = 0;
        var index = Mathf.RoundToInt(xMin / Step);
        for (var x = xMin; x <= xMax + 0.01f; x += Step)
        {
            var name = Mathf.Abs(index) % 2 == 0 ? "SM_Env_Footpath_01" : "SM_Env_Footpath_02";
            var instance = PlaceFootpath(name, new Vector3(x, 0f, PathZ), parent);
            if (instance == null)
            {
                missing?.Add(name + "@" + x.ToString("F1"));
            }
            else
            {
                placed++;
            }

            index++;
        }

        return placed;
    }

    public static void RemoveTrackFootpaths(Transform searchRoot, float halfWidth)
    {
        if (searchRoot == null)
        {
            return;
        }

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
