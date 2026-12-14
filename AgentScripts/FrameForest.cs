using UnityEditor.SceneManagement;
using UnityEngine;

public static class FrameForest
{
    public static string Clean()
    {
        EditorSceneManager.OpenScene(
            "Assets/Scenes/SyntyKitbash/EnchantedForestShop.unity",
            OpenSceneMode.Single);
        return "clean";
    }

    public static string All()
    {
        EditorSceneManager.OpenScene(
            "Assets/Scenes/SyntyKitbash/EnchantedForestShop.unity",
            OpenSceneMode.Single);
        var existing = GameObject.Find("PreviewCamera");
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }

        var go = new GameObject("PreviewCamera");
        var camera = go.AddComponent<Camera>();
        camera.fieldOfView = 60f;
        camera.nearClipPlane = 0.3f;
        camera.clearFlags = CameraClearFlags.Skybox;
        go.transform.SetPositionAndRotation(new Vector3(0f, 4.41f, -13.91f), Quaternion.Euler(2f, 0f, 0f));

        var door = new GameObject("WestDoorCamera");
        var doorCamera = door.AddComponent<Camera>();
        doorCamera.fieldOfView = 40f;
        doorCamera.nearClipPlane = 0.1f;
        doorCamera.clearFlags = CameraClearFlags.SolidColor;
        doorCamera.backgroundColor = new Color(0.15f, 0.35f, 0.85f);
        door.transform.position = new Vector3(-6f, 1.6f, -6f);
        door.transform.LookAt(new Vector3(-10f, 1.4f, 0f));

        var gate = new GameObject("GateCamera");
        var gateCamera = gate.AddComponent<Camera>();
        gateCamera.fieldOfView = 40f;
        gateCamera.nearClipPlane = 0.1f;
        gateCamera.clearFlags = CameraClearFlags.Skybox;
        gate.transform.position = new Vector3(-6.2f, 1.5f, 0f);
        gate.transform.LookAt(new Vector3(-10f, 1.45f, 0f));
        return "framed";
    }
}
