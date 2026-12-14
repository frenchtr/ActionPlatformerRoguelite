using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class InspectPosts
{
    public static string All()
    {
        EditorSceneManager.OpenScene(
            "Assets/Scenes/SyntyKitbash/DarkFantasyShop.unity",
            OpenSceneMode.Single);

        var report = new StringBuilder();
        var gate = GameObject.Find("WestGate");
        var meshFilter = gate.GetComponent<MeshFilter>();
        var xBins = new int[20];
        var zBins = new int[16];
        foreach (var vertex in meshFilter.sharedMesh.vertices)
        {
            if (vertex.y < 1.0f || vertex.y > 2.8f)
            {
                continue;
            }

            var world = meshFilter.transform.TransformPoint(vertex);
            if (world.z < 0.85f || world.z > 1.45f)
            {
                continue;
            }

            var xIndex = Mathf.Clamp((int)((world.x + 10.6f) / 0.08f), 0, xBins.Length - 1);
            xBins[xIndex]++;
            var zIndex = Mathf.Clamp((int)((world.z - 0.85f) / 0.05f), 0, zBins.Length - 1);
            zBins[zIndex]++;
        }

        for (var i = 0; i < xBins.Length; i++)
        {
            if (xBins[i] == 0)
            {
                continue;
            }

            report.AppendLine("x=" + (-10.6f + i * 0.08f).ToString("F2") + " n=" + xBins[i]);
        }

        report.AppendLine("---");
        for (var i = 0; i < zBins.Length; i++)
        {
            if (zBins[i] == 0)
            {
                continue;
            }

            report.AppendLine("z=" + (0.85f + i * 0.05f).ToString("F2") + " n=" + zBins[i]);
        }

        foreach (var transform in gate.GetComponentsInChildren<Transform>())
        {
            var renderer = transform.GetComponent<Renderer>();
            if (renderer == null)
            {
                continue;
            }

            report.AppendLine(
                transform.name
                + " min=" + renderer.bounds.min.ToString("F2")
                + " max=" + renderer.bounds.max.ToString("F2"));
        }

        return report.ToString();
    }
}
