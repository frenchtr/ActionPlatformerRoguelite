#if UNITY_EDITOR
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Edit-mode dump of Horde_02 kitbash surfaces (materials, bounds) for screenshot matching.
/// unity command script run --project-path /agent/repos/actionplatformerroguelite \
///   --file AgentScripts/DumpHorde02KitbashSurfaces.cs --entry DumpHorde02KitbashSurfaces.Run
/// </summary>
public static class DumpHorde02KitbashSurfaces
{
    private const string LogPath = "/opt/cursor/artifacts/dump-horde02-kitbash-surfaces.log";

    public static string Run()
    {
        var log = new StringBuilder();
        var scene = EditorSceneManager.OpenScene(
            "Assets/Scenes/Gameplay/Rooms/Horde_02.unity",
            OpenSceneMode.Single);

        log.AppendLine($"scene={scene.path}");
        foreach (var root in scene.GetRootGameObjects())
        {
            Dump(root.transform, log, 0);
        }

        // Greybox mats as screenshot candidates
        var floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scenes/Greybox/Floor.mat");
        var wallMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scenes/Greybox/Wall.mat");
        if (floorMat != null)
        {
            log.AppendLine(
                $"Greybox/Floor.mat color={(floorMat.HasProperty("_BaseColor") ? floorMat.GetColor("_BaseColor").ToString() : "n/a")} " +
                $"shader={floorMat.shader.name}");
        }

        if (wallMat != null)
        {
            log.AppendLine(
                $"Greybox/Wall.mat color={(wallMat.HasProperty("_BaseColor") ? wallMat.GetColor("_BaseColor").ToString() : "n/a")} " +
                $"shader={wallMat.shader.name}");
        }

        var roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Runtime/Kitbash/Rooms/Room_60x20x22.prefab");
        if (roomPrefab != null)
        {
            log.AppendLine($"Room_60x20x22 prefab children={roomPrefab.transform.childCount}");
            Dump(roomPrefab.transform, log, 0);
        }

        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(LogPath)!);
        System.IO.File.WriteAllText(LogPath, log.ToString());
        Debug.Log(log.ToString());
        return log.ToString().TrimEnd();
    }

    private static void Dump(Transform t, StringBuilder log, int depth)
    {
        var pad = new string(' ', depth * 2);
        var r = t.GetComponent<Renderer>();
        var col = t.GetComponent<Collider>();
        var mat = r != null && r.sharedMaterial != null ? r.sharedMaterial.name : "-";
        var color = "-";
        if (r != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor"))
        {
            color = r.sharedMaterial.GetColor("_BaseColor").ToString();
        }

        log.AppendLine(
            $"{pad}{t.name} pos={t.position:F2} local={t.localPosition:F2} " +
            $"mat={mat} color={color} collider={(col != null ? col.GetType().Name : "-")} " +
            $"bounds={(r != null ? r.bounds.ToString() : col != null ? col.bounds.ToString() : "-")}");

        for (var i = 0; i < t.childCount; i++)
        {
            Dump(t.GetChild(i), log, depth + 1);
        }
    }
}
#endif
