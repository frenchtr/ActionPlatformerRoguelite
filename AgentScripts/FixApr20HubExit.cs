#if UNITY_EDITOR
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Hub;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-shot: snap kitbash couplers to the door plane and park BeginRunExit in the hub doorway.
/// </summary>
public static class FixApr20HubExit
{
    private static readonly (string path, float halfInterior)[] Modules =
    {
        ("Assets/Scenes/Hub.unity", 9f),
        ("Assets/Scenes/Gameplay/Rooms/Gap.unity", 7f),
        ("Assets/Scenes/Gameplay/Rooms/Horde_01.unity", 12f),
        ("Assets/Scenes/Gameplay/Rooms/Horde_02.unity", 10f),
        ("Assets/Scenes/Gameplay/Rooms/Horde_03.unity", 10f),
        ("Assets/Scenes/Gameplay/Rooms/Elite.unity", 9f),
        ("Assets/Scenes/Gameplay/Rooms/Shop.unity", 6f),
        ("Assets/Scenes/Gameplay/Rooms/Boss.unity", 12f),
    };

    public static string Run()
    {
        var log = new StringBuilder();
        foreach (var (path, halfInterior) in Modules)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var couplerOffset = halfInterior + 0.5f;
            var changed = false;

            foreach (var root in scene.GetRootGameObjects())
            {
                changed |= FixCouplersUnder(root.transform, couplerOffset);
            }

            if (path.EndsWith("Hub.unity"))
            {
                changed |= FixBeginRunExit(scene, halfInterior);
            }

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                log.AppendLine($"updated {path}");
            }
            else
            {
                log.AppendLine($"unchanged {path}");
            }
        }

        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    private static bool FixCouplersUnder(Transform root, float couplerOffset)
    {
        var changed = false;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "PreviousRoom")
            {
                var target = new Vector3(-couplerOffset, 0f, 0f);
                if (t.localPosition != target)
                {
                    t.localPosition = target;
                    changed = true;
                }
            }
            else if (t.name == "NextRoom")
            {
                var target = new Vector3(couplerOffset, 0f, 0f);
                if (t.localPosition != target)
                {
                    t.localPosition = target;
                    changed = true;
                }
            }
        }

        return changed;
    }

    private static bool FixBeginRunExit(Scene scene, float halfInterior)
    {
        BeginRunInteractable begin = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            begin = root.GetComponentInChildren<BeginRunInteractable>(true);
            if (begin != null)
            {
                break;
            }
        }

        if (begin == null)
        {
            return false;
        }

        var target = new Vector3(halfInterior - 1f, 0.15f, 0f);
        var changed = false;
        if (begin.transform.position != target)
        {
            begin.transform.position = target;
            changed = true;
        }

        if (begin.TryGetComponent<BoxCollider>(out var box))
        {
            var size = new Vector3(3f, 2.8f, 4f);
            if (box.size != size)
            {
                box.size = size;
                changed = true;
            }

            box.isTrigger = true;
        }

        return changed;
    }
}
#endif
