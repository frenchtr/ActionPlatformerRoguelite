using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Opens Hub prefab contents in a temp scene and frames PreviewCamera for screenshots.
public static class CaptureEnchantedForestHub
{
    const string PrefabPath = "Assets/Scenes/SyntyKitbash/EnchantedForestHub.prefab";

    public static string All()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            return "FAIL missing " + PrefabPath;
        }

        var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        root.name = "EnchantedForestHub";
        root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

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
        camera.tag = "MainCamera";
        go.transform.SetPositionAndRotation(new Vector3(0f, 4.41f, -13.91f), Quaternion.Euler(2f, 0f, 0f));

        var side = new GameObject("SideCamera");
        var sideCam = side.AddComponent<Camera>();
        sideCam.fieldOfView = 55f;
        sideCam.enabled = false;
        side.transform.SetPositionAndRotation(new Vector3(-18f, 6f, -8f), Quaternion.Euler(12f, 50f, 0f));

        var door = new GameObject("WestDoorCamera");
        var doorCam = door.AddComponent<Camera>();
        doorCam.fieldOfView = 40f;
        doorCam.enabled = false;
        door.transform.position = new Vector3(-8f, 1.6f, -6f);
        door.transform.LookAt(new Vector3(-12f, 1.4f, 0f));

        Selection.activeGameObject = root;
        SceneView.lastActiveSceneView?.FrameSelected();
        return "ready cameras=PreviewCamera,SideCamera,WestDoorCamera root=" + root.name
               + " children=" + root.transform.childCount;
    }
}
