using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Opens the Event kitbash scene, frames a side-view camera, and writes a PNG preview.
public static class CaptureEnchantedForestEvent
{
    const string ScenePath = "Assets/Scenes/SyntyKitbash/EnchantedForestEvent.unity";
    const string OutputPath = "/opt/cursor/artifacts/enchanted-forest-event-preview.png";

    public static string All()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var existing = GameObject.Find("PreviewCamera");
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }

        var go = new GameObject("PreviewCamera");
        var camera = go.AddComponent<Camera>();
        camera.fieldOfView = 60f;
        camera.nearClipPlane = 0.3f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.08f, 0.1f, 0.14f, 1f);
        go.transform.SetPositionAndRotation(new Vector3(0f, 4.41f, -13.91f), Quaternion.Euler(2f, 0f, 0f));

        var dir = Path.GetDirectoryName(OutputPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var width = 1600;
        var height = 900;
        var rt = new RenderTexture(width, height, 24);
        camera.targetTexture = rt;
        camera.Render();

        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        camera.targetTexture = null;
        rt.Release();
        Object.DestroyImmediate(rt);

        File.WriteAllBytes(OutputPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(go);

        return "wrote " + OutputPath + " bytes=" + new FileInfo(OutputPath).Length;
    }
}
