using System.Text;
using UnityEditor;
using UnityEngine;

public static class ProbeOpenings
{
    public static string All()
    {
        var report = new StringBuilder();
        report.AppendLine(Scan("SM_Bld_Wall_Archway_01", false));
        report.AppendLine(Scan("SM_Bld_Wall_Archway_02", false));
        report.AppendLine(Scan("SM_Bld_Base_Wall_Door_01", false));
        report.AppendLine(Scan("SM_Bld_Wall_Door_01", true));
        report.AppendLine(Scan("SM_Bld_Wall_Door_Large_01", true));
        report.AppendLine(Scan("SM_Bld_Partition_Door_01", true));
        return report.ToString();
    }

    static string Scan(string name, bool disableDoors)
    {
        var path = Find(name);
        if (path == null)
        {
            return "MISSING " + name;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        if (disableDoors)
        {
            foreach (var transform in instance.GetComponentsInChildren<Transform>(true))
            {
                if (transform.name.Contains("Door"))
                {
                    transform.gameObject.SetActive(false);
                }
            }
        }

        var colliders = instance.GetComponentsInChildren<Collider>(true);
        var text = new StringBuilder();
        text.AppendLine(name + (disableDoors ? " doors-off" : ""));
        foreach (var height in new[] { 0.2f, 1.0f, 1.8f, 2.2f, 2.6f })
        {
            var openFrom = float.NaN;
            var openTo = float.NaN;
            var inRun = false;
            for (var x = -6f; x <= 1f; x += 0.05f)
            {
                var open = !Blocked(colliders, x, height);
                if (open && !inRun)
                {
                    openFrom = x;
                    inRun = true;
                }

                if (!open && inRun)
                {
                    openTo = x - 0.05f;
                    text.AppendLine(
                        "  y=" + height.ToString("0.00")
                        + " open " + openFrom.ToString("0.00")
                        + " to " + openTo.ToString("0.00")
                        + " width=" + (openTo - openFrom).ToString("0.00"));
                    inRun = false;
                }
            }

            if (inRun)
            {
                text.AppendLine("  y=" + height.ToString("0.00") + " open through the sample edge");
            }
        }

        Object.DestroyImmediate(instance);
        return text.ToString();
    }

    static bool Blocked(Collider[] colliders, float x, float y)
    {
        var ray = new Ray(new Vector3(x, y, -3f), Vector3.forward);
        foreach (var collider in colliders)
        {
            if (!collider.enabled || !collider.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (collider.Raycast(ray, out _, 6f))
            {
                return true;
            }
        }

        return false;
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
}
