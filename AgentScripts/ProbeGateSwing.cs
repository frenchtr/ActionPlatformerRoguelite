using System.Text;
using UnityEditor;
using UnityEngine;

public static class ProbeGateSwing
{
    public static string All()
    {
        var path = Find("SM_Bld_Gates_Cemetary_02");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var closed = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        closed.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var report = new StringBuilder();
        foreach (var collider in closed.GetComponentsInChildren<Collider>())
        {
            var mesh = collider as MeshCollider;
            report.AppendLine(
                "col " + collider.name
                + " " + collider.GetType().Name
                + " convex=" + (mesh != null && mesh.convex)
                + " bounds=" + Format(collider.bounds.min) + ".." + Format(collider.bounds.max));
        }

        Object.DestroyImmediate(closed);

        foreach (var axis in new[] { "y", "x", "z" })
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var transform in instance.GetComponentsInChildren<Transform>())
            {
                if (!transform.name.Contains("Door_"))
                {
                    continue;
                }

                var euler = axis == "y" ? new Vector3(0f, 90f, 0f) : axis == "x" ? new Vector3(90f, 0f, 0f) : new Vector3(0f, 0f, 90f);
                transform.localRotation = Quaternion.Euler(euler);
                var bounds = RendererBounds(transform.gameObject);
                report.AppendLine(axis + " " + transform.name + " min=" + Format(bounds.min) + " max=" + Format(bounds.max));
            }

            Object.DestroyImmediate(instance);
        }

        return report.ToString();
    }

    static Bounds RendererBounds(GameObject root)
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
