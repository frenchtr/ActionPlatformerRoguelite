using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class InspectJoints
{
    public static string All()
    {
        EditorSceneManager.OpenScene(
            "Assets/Scenes/SyntyKitbash/DarkFantasyShop.unity",
            OpenSceneMode.Single);

        var report = new StringBuilder();
        var shop = GameObject.Find("DarkFantasyShop");
        float beamTop = float.MinValue;
        float ceilingBottom = float.MaxValue;
        var beamCount = 0;
        var ceilingCount = 0;

        foreach (var renderer in shop.GetComponentsInChildren<Renderer>())
        {
            var name = renderer.name;
            if (name.Contains("Beam_02"))
            {
                beamTop = Mathf.Max(beamTop, renderer.bounds.max.y);
                beamCount++;
            }

            if (name.Contains("Floor") && renderer.bounds.min.y > 3f)
            {
                ceilingBottom = Mathf.Min(ceilingBottom, renderer.bounds.min.y);
                ceilingCount++;
            }
        }

        report.AppendLine("beams=" + beamCount + " top=" + beamTop.ToString("F3"));
        report.AppendLine("ceilings=" + ceilingCount + " bottom=" + ceilingBottom.ToString("F3"));

        foreach (var transform in shop.GetComponentsInChildren<Transform>())
        {
            if (!transform.name.Contains("Wall_Half") && !transform.name.Contains("Gates") && !transform.name.Contains("Trim_03"))
            {
                continue;
            }

            var renderer = transform.GetComponent<Renderer>();
            if (renderer == null)
            {
                renderer = transform.GetComponentInChildren<Renderer>();
            }

            if (renderer == null || renderer.transform != transform && !transform.name.Contains("Gates"))
            {
                if (!transform.name.StartsWith("SM_Bld_Base_Wall_Half") && !transform.name.StartsWith("West") && !transform.name.StartsWith("East") && !transform.name.StartsWith("SM_Bld_Gates"))
                {
                    continue;
                }
            }

            if (transform.parent != null && transform.parent.name.Contains("Gates"))
            {
                continue;
            }

            var bounds = transform.GetComponent<Renderer>() != null
                ? transform.GetComponent<Renderer>().bounds
                : Combined(transform.gameObject);
            report.AppendLine(
                transform.name
                + " pos=" + transform.position.ToString("F2")
                + " min=" + bounds.min.ToString("F2")
                + " max=" + bounds.max.ToString("F2"));
        }

        var gate = GameObject.Find("WestGate");
        var meshFilter = gate.GetComponent<MeshFilter>();
        if (meshFilter == null)
        {
            meshFilter = gate.GetComponentInChildren<MeshFilter>();
        }

        report.AppendLine("gateMesh=" + meshFilter.name + " verts=" + meshFilter.sharedMesh.vertexCount);
        var highZMin = float.MaxValue;
        var highZMax = float.MinValue;
        var lowZMin = float.MaxValue;
        var lowZMax = float.MinValue;
        foreach (var vertex in meshFilter.sharedMesh.vertices)
        {
            var world = meshFilter.transform.TransformPoint(vertex);
            if (vertex.y > 1.2f)
            {
                highZMin = Mathf.Min(highZMin, world.z);
                highZMax = Mathf.Max(highZMax, world.z);
            }

            if (vertex.y < 0.4f)
            {
                lowZMin = Mathf.Min(lowZMin, world.z);
                lowZMax = Mathf.Max(lowZMax, world.z);
            }
        }

        report.AppendLine("gateHighZ " + highZMin.ToString("F2") + " .. " + highZMax.ToString("F2"));
        report.AppendLine("gateLowZ " + lowZMin.ToString("F2") + " .. " + lowZMax.ToString("F2"));

        var postXMin = float.MaxValue;
        var postXMax = float.MinValue;
        var southXMin = float.MaxValue;
        var southXMax = float.MinValue;
        foreach (var vertex in meshFilter.sharedMesh.vertices)
        {
            var world = meshFilter.transform.TransformPoint(vertex);
            if (vertex.y < 0.8f || vertex.y > 3.2f)
            {
                continue;
            }

            if (world.z < -1.15f)
            {
                southXMin = Mathf.Min(southXMin, world.x);
                southXMax = Mathf.Max(southXMax, world.x);
            }

            if (Mathf.Abs(world.z) > 1.15f)
            {
                postXMin = Mathf.Min(postXMin, world.x);
                postXMax = Mathf.Max(postXMax, world.x);
            }
        }

        report.AppendLine("postX " + postXMin.ToString("F2") + " .. " + postXMax.ToString("F2"));
        report.AppendLine("southPostX " + southXMin.ToString("F2") + " .. " + southXMax.ToString("F2"));

        var bins = new int[40];
        foreach (var vertex in meshFilter.sharedMesh.vertices)
        {
            var world = meshFilter.transform.TransformPoint(vertex);
            if (vertex.y < 0.6f || vertex.y > 3.1f)
            {
                continue;
            }

            var index = Mathf.Clamp((int)((world.z + 2f) / 0.1f), 0, bins.Length - 1);
            bins[index]++;
        }

        for (var i = 0; i < bins.Length; i++)
        {
            if (bins[i] == 0)
            {
                continue;
            }

            report.AppendLine("z=" + (-2f + i * 0.1f).ToString("F1") + " n=" + bins[i]);
        }

        return report.ToString();
    }

    static Bounds Combined(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return bounds;
    }
}
