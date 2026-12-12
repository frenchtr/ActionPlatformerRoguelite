using System.Text;
using UnityEditor;
using UnityEngine;

public static class ProbeElvenDoors
{
    public static string All()
    {
        var report = new StringBuilder();
        report.Append(Scan("SM_Bld_Wall_Doorway_Double_01"));
        report.Append(Scan("SM_Bld_Base_Wall_Door_Double_Large_01"));
        report.Append(Scan("SM_Bld_Base_Wall_Door_Double_01"));
        report.Append(Scan("SM_Bld_Wall_Doorway_01"));
        return report.ToString();
    }

    static string Scan(string name)
    {
        var path = Find(name);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        var meshFilter = instance.GetComponent<MeshFilter>();
        if (meshFilter == null)
        {
            meshFilter = instance.GetComponentInChildren<MeshFilter>();
        }

        var bins = new int[60];
        var minX = float.MaxValue;
        var maxX = float.MinValue;
        foreach (var vertex in meshFilter.sharedMesh.vertices)
        {
            if (vertex.y < 0.5f || vertex.y > 2.2f)
            {
                continue;
            }

            var world = meshFilter.transform.TransformPoint(vertex);
            minX = Mathf.Min(minX, world.x);
            maxX = Mathf.Max(maxX, world.x);
            var index = Mathf.Clamp((int)((world.x + 5.2f) / 0.1f), 0, bins.Length - 1);
            bins[index]++;
        }

        var report = new StringBuilder();
        report.AppendLine(name + " midX " + minX.ToString("F2") + ".." + maxX.ToString("F2"));
        var gap = false;
        for (var i = 0; i < bins.Length; i++)
        {
            var x = -5.2f + i * 0.1f;
            if (bins[i] == 0)
            {
                if (!gap && x > minX && x < maxX)
                {
                    report.Append(" gap");
                    gap = true;
                }

                continue;
            }

            if (gap)
            {
                report.Append(".." + x.ToString("F2"));
                gap = false;
            }
        }

        if (gap)
        {
            report.Append("..end");
        }

        report.AppendLine();
        Object.DestroyImmediate(instance);
        return report.ToString();
    }

    static string Find(string name)
    {
        foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab"))
        {
            var candidate = AssetDatabase.GUIDToAssetPath(guid);
            if (candidate.EndsWith("/" + name + ".prefab") && candidate.Contains("PolygonElvenRealm"))
            {
                return candidate;
            }
        }

        return null;
    }
}
