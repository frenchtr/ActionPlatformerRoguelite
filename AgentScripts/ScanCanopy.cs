using System.Text;
using UnityEditor;
using UnityEngine;

public static class ScanCanopy
{
    public static string All()
    {
        var path = "Assets/Synty/PolygonNatureBiomes/PNB_Enchanted_Forest/Prefabs/SM_Env_Background_Trees_01.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        var bins = new int[14];
        var minY = new float[14];
        var maxY = new float[14];
        for (var i = 0; i < bins.Length; i++)
        {
            minY[i] = 999f;
            maxY[i] = -999f;
        }

        foreach (var filter in instance.GetComponentsInChildren<MeshFilter>())
        {
            var mesh = filter.sharedMesh;
            if (mesh == null)
            {
                continue;
            }

            foreach (var vertex in mesh.vertices)
            {
                var world = filter.transform.TransformPoint(vertex);
                var index = Mathf.Clamp(Mathf.FloorToInt((world.z + 110f) / 10f), 0, bins.Length - 1);
                bins[index]++;
                minY[index] = Mathf.Min(minY[index], world.y);
                maxY[index] = Mathf.Max(maxY[index], world.y);
            }
        }

        var report = new StringBuilder();
        for (var i = 0; i < bins.Length; i++)
        {
            if (bins[i] == 0)
            {
                continue;
            }

            var z = -110f + i * 10f;
            report.AppendLine("z " + z.ToString("F0") + " count=" + bins[i] + " y=" + minY[i].ToString("F1") + ".." + maxY[i].ToString("F1"));
        }

        Object.DestroyImmediate(instance);
        return report.ToString();
    }
}
