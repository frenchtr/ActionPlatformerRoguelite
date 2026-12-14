using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FindSquiggle
{
    public static string All()
    {
        EditorSceneManager.OpenScene(
            "Assets/Scenes/SyntyKitbash/EnchantedForestShop.unity",
            OpenSceneMode.Single);
        var report = new StringBuilder();
        var root = GameObject.Find("Stall");
        foreach (Transform child in root.transform)
        {
            var renderers = child.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                continue;
            }

            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            if (bounds.max.y < 1.05f || Mathf.Abs(bounds.center.x) > 3f)
            {
                continue;
            }

            report.AppendLine(child.name + " y=" + bounds.min.y.ToString("F2") + ".." + bounds.max.y.ToString("F2") + " x=" + bounds.center.x.ToString("F2") + " z=" + bounds.center.z.ToString("F2"));
        }

        return report.ToString();
    }
}
