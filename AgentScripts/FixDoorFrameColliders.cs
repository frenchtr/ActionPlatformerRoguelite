#if UNITY_EDITOR
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Kitbash Door "Frame" is a solid ProBuilder slab (not a hollow frame). It blocked the opening
/// with a MeshCollider, and still visually seals the doorway after colliders were stripped.
/// Disable Frame objects and keep colliders only on the moving leaf.
/// </summary>
public static class FixDoorFrameColliders
{
    private const string DoorPrefabPath = "Assets/Runtime/Kitbash/Door.prefab";
    private const string GatePrefabPath = "Assets/Runtime/Kitbash/Gate.prefab";
    private const string GateScenePath = "Assets/Scenes/Gameplay/Rooms/Gate.unity";

    public static string Run()
    {
        var log = new StringBuilder();
        log.AppendLine(StripFramesInPrefab(DoorPrefabPath));
        log.AppendLine(StripFramesInPrefab(GatePrefabPath));
        log.AppendLine(StripFramesInScene(GateScenePath));
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    private static string StripFramesInPrefab(string path)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        var disabled = 0;
        var removedCols = 0;
        try
        {
            disabled = DisableFrames(root.transform, ref removedCols);
            EnsureLeafColliders(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return $"{path}: framesDisabled={disabled} collidersRemoved={removedCols}";
    }

    private static string StripFramesInScene(string path)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var removedCols = 0;
        var disabled = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            disabled += DisableFrames(root.transform, ref removedCols);
            EnsureLeafColliders(root);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"{path}: framesDisabled={disabled} collidersRemoved={removedCols}";
    }

    private static int DisableFrames(Transform root, ref int removedCols)
    {
        var disabled = 0;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != "Frame")
            {
                continue;
            }

            foreach (var col in t.GetComponents<Collider>())
            {
                Object.DestroyImmediate(col);
                removedCols++;
            }

            if (t.gameObject.activeSelf)
            {
                t.gameObject.SetActive(false);
                disabled++;
            }
        }

        return disabled;
    }

    private static void EnsureLeafColliders(GameObject root)
    {
        foreach (var door in root.GetComponentsInChildren<Door>(true))
        {
            var so = new SerializedObject(door);
            var leaf = so.FindProperty("doorTransform").objectReferenceValue as Transform;
            if (leaf == null)
            {
                continue;
            }

            if (leaf.GetComponent<MeshCollider>() == null && leaf.GetComponent<MeshFilter>() != null)
            {
                var mc = leaf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = leaf.GetComponent<MeshFilter>().sharedMesh;
                mc.convex = false;
            }
        }
    }
}
#endif
