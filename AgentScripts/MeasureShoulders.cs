using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MeasureShoulders
{
    public static string All()
    {
        EditorSceneManager.OpenScene(
            "Assets/Scenes/SyntyKitbash/EnchantedForestShop.unity",
            OpenSceneMode.Single);
        var report = new StringBuilder();
        var root = GameObject.Find("Shoulders");
        var i = 0;
        foreach (Transform child in root.transform)
        {
            if (!child.name.Contains("Rock"))
            {
                continue;
            }

            var renderers = child.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            for (var r = 1; r < renderers.Length; r++)
            {
                bounds.Encapsulate(renderers[r].bounds);
            }

            report.AppendLine(
                i + " " + child.name
                + " x=" + bounds.min.x.ToString("F1") + ".." + bounds.max.x.ToString("F1")
                + " z=" + bounds.min.z.ToString("F1") + ".." + bounds.max.z.ToString("F1")
                + " y=" + bounds.max.y.ToString("F1"));
            i++;
        }

        return report.ToString();
    }
}
