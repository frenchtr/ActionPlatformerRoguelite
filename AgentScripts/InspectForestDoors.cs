using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class InspectForestDoors
{
    public static string All()
    {
        EditorSceneManager.OpenScene(
            "Assets/Scenes/SyntyKitbash/EnchantedForestShop.unity",
            OpenSceneMode.Single);
        var report = new StringBuilder();
        var shop = GameObject.Find("EnchantedForestShop");
        foreach (var transform in shop.GetComponentsInChildren<Transform>())
        {
            var name = transform.name;
            if (!name.Contains("Door") && !name.Contains("Beam_01"))
            {
                continue;
            }

            var renderer = transform.GetComponent<Renderer>();
            if (renderer == null)
            {
                continue;
            }

            report.AppendLine(
                name
                + " pos=" + transform.position.ToString("F2")
                + " y=" + transform.eulerAngles.y.ToString("F0")
                + " min=" + renderer.bounds.min.ToString("F2")
                + " max=" + renderer.bounds.max.ToString("F2"));
            if (name.Contains("Beam"))
            {
                break;
            }
        }

        return report.ToString();
    }
}
