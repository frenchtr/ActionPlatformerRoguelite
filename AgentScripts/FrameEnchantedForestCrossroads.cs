using UnityEditor.SceneManagement;
using UnityEngine;

public static class FrameEnchantedForestCrossroads
{
    const string ScenePath = "Assets/Scenes/SyntyKitbash/EnchantedForestCrossroads.unity";

    public static string Clean()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        return "clean";
    }

    public static string All()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Destroy("PreviewCamera");

        var go = new GameObject("PreviewCamera");
        var camera = go.AddComponent<Camera>();
        camera.fieldOfView = 60f;
        camera.nearClipPlane = 0.3f;
        camera.clearFlags = CameraClearFlags.Skybox;
        go.transform.SetPositionAndRotation(new Vector3(0f, 4.41f, -13.91f), Quaternion.Euler(2f, 0f, 0f));
        return "framed";
    }

    static void Destroy(string name)
    {
        var existing = GameObject.Find(name);
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }
    }
}
