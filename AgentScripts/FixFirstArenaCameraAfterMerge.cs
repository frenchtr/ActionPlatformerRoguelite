using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FixFirstArenaCameraAfterMerge
{
    private const string ScenePath = "Assets/Scenes/FirstArena.unity";
    private const string MainCameraPrefabPath = "Assets/Runtime/PlayerCharacter/Main Camera.prefab";
    private const string VirtualCameraPrefabPath = "Assets/Runtime/PlayerCharacter/DefaultVirtualCamera.prefab";
    private const string GlobalVolumePrefabPath = "Assets/Runtime/PlayerCharacter/Global Volume.prefab";

    public static string Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // Remove broken SideViewCamera / Main Camera missing-prefab stubs.
        foreach (var root in scene.GetRootGameObjects().ToArray())
        {
            var name = root.name;
            if (name.Contains("Missing Prefab") || name == "Main Camera" || name == "CM SideView" || name.Contains("SideView"))
            {
                Object.DestroyImmediate(root);
            }
        }

        var mainCamPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MainCameraPrefabPath);
        var vcamPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VirtualCameraPrefabPath);
        var volumePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalVolumePrefabPath);

        if (mainCamPrefab == null || vcamPrefab == null)
        {
            throw new System.InvalidOperationException("Camera prefabs missing after APR-9 merge.");
        }

        var mainCam = (GameObject)PrefabUtility.InstantiatePrefab(mainCamPrefab, scene);
        mainCam.name = "Main Camera";

        var vcam = (GameObject)PrefabUtility.InstantiatePrefab(vcamPrefab, scene);
        vcam.name = "DefaultVirtualCamera";

        if (volumePrefab != null && Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0)
        {
            var volume = (GameObject)PrefabUtility.InstantiatePrefab(volumePrefab, scene);
            volume.name = "Global Volume";
        }

        var player = GameObject.Find("PlayerCharacter");
        var cinemachineCamera = vcam.GetComponent<Unity.Cinemachine.CinemachineCamera>();
        if (player != null && cinemachineCamera != null)
        {
            cinemachineCamera.Follow = player.transform;
            EditorUtility.SetDirty(cinemachineCamera);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "FirstArena camera rewired to Main Camera + DefaultVirtualCamera prefabs.";
    }
}
