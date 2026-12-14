using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Opens Training prefab contents in a temp scene and frames PreviewCamera for screenshots.
public static class CaptureEnchantedForestTraining
{
    const string PrefabPath = "Assets/Scenes/SyntyKitbash/EnchantedForestTraining.prefab";

    public static string All()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            return "FAIL missing " + PrefabPath;
        }

        var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        root.name = "EnchantedForestTraining";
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
        // Slightly higher / farther so edge rim rocks never wall off the play strip.
        go.transform.SetPositionAndRotation(new Vector3(4f, 5.2f, -17.5f), Quaternion.Euler(6f, 0f, 0f));

        var side = new GameObject("SideCamera");
        var sideCam = side.AddComponent<Camera>();
        sideCam.fieldOfView = 55f;
        sideCam.enabled = false;
        side.transform.SetPositionAndRotation(new Vector3(-22f, 7f, -10f), Quaternion.Euler(14f, 48f, 0f));

        Selection.activeGameObject = root;
        SceneView.lastActiveSceneView?.FrameSelected();
        return "ready cameras=PreviewCamera,SideCamera root=" + root.name
               + " children=" + root.transform.childCount;
    }
}
