using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ProbeShopPieces
{
    public static string All()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var report = new StringBuilder();
        report.AppendLine("scene=" + scene.path + " dirty=" + scene.isDirty + " playmode=" + EditorApplication.isPlaying);

        report.AppendLine(Describe("SM_Bld_Base_Wall_Door_01"));
        report.AppendLine(Describe("SM_Bld_Wall_Archway_01"));
        report.AppendLine(Describe("SM_Bld_Wall_Archway_02"));
        report.AppendLine(Describe("SM_Bld_Wall_Door_01"));
        report.AppendLine(Describe("SM_Bld_Wall_Door_Large_01"));
        return report.ToString();
    }

    static string Describe(string name)
    {
        var path = Find(name);
        if (path == null)
        {
            return "MISSING " + name;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var renderers = instance.GetComponentsInChildren<Renderer>();
        var hasBounds = false;
        var bounds = new Bounds();
        foreach (var renderer in renderers)
        {
            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        var text = new StringBuilder();
        text.AppendLine(name + " size=" + Format(bounds.size) + " min=" + Format(bounds.min) + " max=" + Format(bounds.max));
        foreach (var transform in instance.GetComponentsInChildren<Transform>(true))
        {
            if (transform == instance.transform)
            {
                continue;
            }

            text.AppendLine("  child " + transform.name + " pos=" + Format(transform.localPosition));
        }

        foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
        {
            var colliderBounds = collider.bounds;
            text.AppendLine(
                "  col " + collider.GetType().Name
                + " " + collider.name
                + " min=" + Format(colliderBounds.min)
                + " max=" + Format(colliderBounds.max));
        }

        Object.DestroyImmediate(instance);
        return text.ToString();
    }

    static string Find(string name)
    {
        foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab"))
        {
            var candidate = AssetDatabase.GUIDToAssetPath(guid);
            if (candidate.EndsWith("/" + name + ".prefab") && candidate.Contains("PolygonDarkFantasy"))
            {
                return candidate;
            }
        }

        return null;
    }

    static string Format(Vector3 value)
    {
        return value.x.ToString("0.00") + "," + value.y.ToString("0.00") + "," + value.z.ToString("0.00");
    }
}
