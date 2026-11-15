#if UNITY_EDITOR
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Clears stale Door currentState overrides (Opening/Open) left on Gate scene/prefab instances
/// so doors boot Closed with the leaf at the closed pose.
/// </summary>
public static class FixGateDoorStates
{
    private static readonly string[] Paths =
    {
        "Assets/Scenes/Gameplay/Rooms/Gate.unity",
        "Assets/Runtime/Kitbash/Gate.prefab",
        "Assets/Runtime/Kitbash/Door.prefab",
    };

    public static string Run()
    {
        var log = new StringBuilder();
        foreach (var path in Paths)
        {
            if (path.EndsWith(".unity"))
            {
                log.AppendLine(FixScene(path));
            }
            else
            {
                log.AppendLine(FixPrefab(path));
            }
        }

        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    private static string FixScene(string path)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var fixedCount = 0;
        foreach (var door in Object.FindObjectsByType<Door>(FindObjectsInactive.Include))
        {
            if (ResetDoor(door))
            {
                fixedCount++;
                EditorUtility.SetDirty(door);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"{path}: resetDoors={fixedCount}";
    }

    private static string FixPrefab(string path)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        var fixedCount = 0;
        try
        {
            foreach (var door in root.GetComponentsInChildren<Door>(true))
            {
                if (ResetDoor(door))
                {
                    fixedCount++;
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return $"{path}: resetDoors={fixedCount}";
    }

    private static bool ResetDoor(Door door)
    {
        var so = new SerializedObject(door);
        var stateProp = so.FindProperty("currentState");
        var leafProp = so.FindProperty("doorTransform");
        var closeProp = so.FindProperty("closeTransition.Destination");
        var changed = false;

        if (stateProp != null && stateProp.intValue != (int)DoorState.Closed)
        {
            stateProp.intValue = (int)DoorState.Closed;
            changed = true;
        }

        var leaf = leafProp?.objectReferenceValue as Transform;
        if (leaf == null)
        {
            var child = door.transform.Find("Door");
            if (child != null && leafProp != null)
            {
                leafProp.objectReferenceValue = child;
                leaf = child;
                changed = true;
            }
        }

        if (leaf != null && closeProp != null)
        {
            var closed = closeProp.vector3Value;
            if ((leaf.localPosition - closed).sqrMagnitude > 0.0001f)
            {
                leaf.localPosition = closed;
                changed = true;
            }
        }

        if (changed)
        {
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        return changed;
    }
}
#endif
