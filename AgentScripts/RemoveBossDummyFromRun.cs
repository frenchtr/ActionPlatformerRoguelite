using System.Linq;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Removes BossDummy from the Run scene so FirstArena is enemy-clear only.
/// </summary>
public static class RemoveBossDummyFromRun
{
    private const string RunScenePath = "Assets/Scenes/Run.unity";

    public static string Run()
    {
        var scene = EditorSceneManager.OpenScene(RunScenePath, OpenSceneMode.Single);
        var bosses = Object.FindObjectsByType<BossMarker>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var removed = 0;
        foreach (var boss in bosses)
        {
            var root = boss.transform.root.gameObject;
            Debug.Log($"[RemoveBossDummyFromRun] Removing {root.name}", root);
            Object.DestroyImmediate(root);
            removed++;
        }

        // Also catch by name if marker was missing.
        var byName = GameObject.Find("BossDummy");
        if (byName != null)
        {
            Object.DestroyImmediate(byName);
            removed++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return $"Removed {removed} boss object(s) from {RunScenePath}. Remaining BossMarker={Object.FindObjectsByType<BossMarker>(FindObjectsSortMode.None).Length}";
    }
}
