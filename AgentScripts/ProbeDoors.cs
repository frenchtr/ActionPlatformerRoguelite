using System.Text;
using UnityEditor;
using UnityEngine;

public static class ProbeDoors
{
    static readonly string[] Names =
    {
        "SM_Bld_Gates_Cemetary_01",
        "SM_Bld_Gates_Cemetary_02",
        "SM_Bld_Base_Wall_Door_Double_01",
        "SM_Bld_Base_Wall_Door_Double_Large_01",
        "SM_Bld_Wall_Door_01",
        "SM_Bld_Partition_Door_01",
        "SM_Bld_Door_01",
        "SM_Prop_Crypt_Door_01",
    };

    public static string All()
    {
        var report = new StringBuilder();
        foreach (var name in Names)
        {
            report.AppendLine(Describe(name));
        }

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
        var text = new StringBuilder();
        var bounds = WorldBounds(instance);
        text.AppendLine(name + " size=" + Format(bounds.size) + " min=" + Format(bounds.min) + " max=" + Format(bounds.max));
        text.AppendLine("  animator=" + instance.GetComponentInChildren<Animator>(true));
        text.AppendLine("  animation=" + instance.GetComponentInChildren<Animation>(true));
        foreach (var transform in instance.GetComponentsInChildren<Transform>(true))
        {
            if (transform == instance.transform)
            {
                continue;
            }

            var childBounds = WorldBounds(transform.gameObject);
            text.AppendLine(
                "  " + transform.name
                + " local=" + Format(transform.localPosition)
                + " size=" + Format(childBounds.size)
                + " min=" + Format(childBounds.min)
                + " max=" + Format(childBounds.max));
        }

        Object.DestroyImmediate(instance);
        return text.ToString();
    }

    static Bounds WorldBounds(GameObject root)
    {
        var hasBounds = false;
        var bounds = new Bounds();
        foreach (var renderer in root.GetComponentsInChildren<Renderer>())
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

        return bounds;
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
