using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Lays a continuous elven footpath along the outdoor arena door track (y=0, z≈0)
// from west edge through both gates to east edge, without rebuilding the whole scene.
public static class AddOutdoorArenaThroughPath
{
    const string ScenePath = "Assets/Scenes/SyntyKitbash/EnchantedForestOutdoorArena.unity";
    const float HalfWidth = 72f;
    const float PathZ = 1.25f;
    const float Step = 2.5f;
    const string PathRootName = "ThroughPath";

    public static string All()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var arena = GameObject.Find("EnchantedForestOutdoorArena");
        if (arena == null)
        {
            return "missing EnchantedForestOutdoorArena root";
        }

        var existing = arena.transform.Find(PathRootName);
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
        }

        // Drop any leftover threshold-only footpath tiles under Ground that sit on the track.
        var ground = arena.transform.Find("Ground");
        if (ground != null)
        {
            var toRemove = new List<GameObject>();
            foreach (Transform child in ground)
            {
                if (!child.name.StartsWith("SM_Env_Footpath"))
                {
                    continue;
                }

                var x = child.position.x;
                if (x >= -HalfWidth - 2f && x <= HalfWidth + 2f && Mathf.Abs(child.position.z - PathZ) < 0.5f)
                {
                    toRemove.Add(child.gameObject);
                }
            }

            foreach (var go in toRemove)
            {
                Object.DestroyImmediate(go);
            }
        }

        var pathRoot = new GameObject(PathRootName);
        pathRoot.transform.SetParent(arena.transform, false);

        var placed = 0;
        var missing = new List<string>();
        var index = 0;
        for (var x = -HalfWidth - 1f; x <= HalfWidth + 1f + 0.01f; x += Step)
        {
            var name = index % 2 == 0 ? "SM_Env_Footpath_01" : "SM_Env_Footpath_02";
            var instance = Place(name, new Vector3(x, 0f, PathZ), pathRoot.transform);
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

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        var report = new StringBuilder("saved " + ScenePath + " tiles=" + placed);
        if (missing.Count > 0)
        {
            report.Append(" missing=" + string.Join(",", missing));
        }

        return report.ToString();
    }

    static GameObject Place(string name, Vector3 position, Transform parent)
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
