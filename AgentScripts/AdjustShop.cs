using UnityEditor.SceneManagement;
using UnityEngine;

public static class AdjustShop
{
    public static string All()
    {
        var removed = 0;
        foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name == "ShopCamera")
            {
                Object.DestroyImmediate(root);
                removed++;
            }
        }

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "removed cameras=" + removed;
    }
}
