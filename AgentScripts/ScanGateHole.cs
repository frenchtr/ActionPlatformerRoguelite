using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ScanGateHole
{
    public static string All()
    {
        EditorSceneManager.OpenScene(
            "Assets/Scenes/SyntyKitbash/EnchantedForestShop.unity",
            OpenSceneMode.Single);
        var report = new StringBuilder();
        var wall = GameObject.Find("SM_Bld_Base_Wall_Door_Double_01");
        Scan("wall", wall, report);
        Scan("left", GameObject.Find("WestDoorLeft"), report);
        Scan("right", GameObject.Find("WestDoorRight"), report);
        return report.ToString();
    }

    static void Scan(string label, GameObject go, StringBuilder report)
    {
        var bins = new int[50];
        foreach (var filter in go.GetComponentsInChildren<MeshFilter>())
        {
            var mesh = filter.sharedMesh;
            if (mesh == null)
            {
                continue;
            }

            foreach (var vertex in mesh.vertices)
            {
                var world = filter.transform.TransformPoint(vertex);
                if (world.y < 0.7f || world.y > 2.2f)
                {
                    continue;
                }

                var index = Mathf.Clamp(Mathf.FloorToInt((world.z + 1.5f) * 10f), 0, bins.Length - 1);
                bins[index]++;
            }
        }

        report.Append(label);
        for (var i = 0; i < bins.Length; i++)
        {
            if (bins[i] == 0)
            {
                continue;
            }

            var z = -1.5f + i * 0.1f;
            report.Append(" " + z.ToString("F1") + ":" + bins[i]);
        }

        report.AppendLine();
    }
}
