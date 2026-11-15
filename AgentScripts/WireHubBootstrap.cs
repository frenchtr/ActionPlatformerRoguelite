using TravisRFrench.ActionPlatformerRoguelite.Runtime.Hub;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WireHubBootstrap
{
    public static string Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Hub.unity", OpenSceneMode.Single);
        var existing = Object.FindAnyObjectByType<HubBootstrap>();
        if (existing == null)
        {
            var go = new GameObject("HubBootstrap");
            go.AddComponent<HubBootstrap>();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "HubBootstrap present in Hub.unity";
    }
}
