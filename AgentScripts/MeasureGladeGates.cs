using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MeasureGladeGates
{
    public static string All()
    {
        EditorSceneManager.OpenScene(
            "Assets/Scenes/SyntyKitbash/EnchantedForestShop.unity",
            OpenSceneMode.Single);
        var report = new StringBuilder();
        var root = GameObject.Find("EnchantedForestShop");
        foreach (var transform in root.GetComponentsInChildren<Transform>(true))
        {
            var n = transform.name;
            if (!n.Contains("Door") && !n.Contains("Pillar") && !n.Contains("Beam"))
            {
                continue;
            }

            var renderers = transform.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                continue;
            }

            var b = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++)
            {
                b.Encapsulate(renderers[i].bounds);
            }

            if (Mathf.Abs(transform.position.x) < 6f)
            {
                continue;
            }

            report.AppendLine(n + " pos=" + transform.position.ToString("F2") + " boundsZ=" + b.min.z.ToString("F2") + ".." + b.max.z.ToString("F2") + " Y=" + b.min.y.ToString("F2") + ".." + b.max.y.ToString("F2") + " X=" + b.min.x.ToString("F2") + ".." + b.max.x.ToString("F2"));
        }

        return report.ToString();
    }
}
