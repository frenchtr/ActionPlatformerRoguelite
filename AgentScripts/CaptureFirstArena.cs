using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Renders FirstArena from an elevated overview camera into a PNG.
/// Works around batchmode Scene View capture when GPU/display capture is unavailable.
/// </summary>
public static class CaptureFirstArena
{
    public static string Run(string outputPath)
    {
        if (string.IsNullOrEmpty(outputPath))
            outputPath = "/opt/cursor/artifacts/first-arena-greybox.png";

        var dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        // Elevated three-quarter view of the arena for greybox readability.
        var go = new GameObject("__CaptureCamera");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.18f, 0.19f, 0.22f, 1f);
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            cam.enabled = false;
            go.transform.position = new Vector3(-6f, 18f, -22f);
            go.transform.LookAt(new Vector3(0f, 1f, 0f));

            const int width = 1600;
            const int height = 900;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var prev = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                var png = tex.EncodeToPNG();
                File.WriteAllBytes(outputPath, png);
                Object.DestroyImmediate(tex);
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = prev;
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }
        finally
        {
            Object.DestroyImmediate(go);
        }

        var info = new FileInfo(outputPath);
        return $"Wrote {outputPath} bytes={info.Length} exists={info.Exists}";
    }
}
