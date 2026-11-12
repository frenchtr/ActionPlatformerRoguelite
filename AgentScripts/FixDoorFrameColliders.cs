#if UNITY_EDITOR
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Door Frame meshes kept a solid MeshCollider across the opening, so even an open leaf blocked the player.
/// </summary>
public static class FixDoorFrameColliders
{
    private const string DoorPrefabPath = "Assets/Runtime/Kitbash/Door.prefab";
    private const string GatePrefabPath = "Assets/Runtime/Kitbash/Gate.prefab";

    public static string Run()
    {
        var log = new StringBuilder();
        log.AppendLine(StripFrameColliders(DoorPrefabPath));
        log.AppendLine(StripFrameColliders(GatePrefabPath));
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    private static string StripFrameColliders(string path)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        var removed = 0;
        try
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "Frame")
                {
                    continue;
                }

                foreach (var col in t.GetComponents<Collider>())
                {
                    Object.DestroyImmediate(col);
                    removed++;
                }
            }

            // Ensure moving door leaves keep colliders (and only on the leaf, not the Door script root).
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

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return $"{path}: removed Frame colliders={removed}";
    }
}
#endif
