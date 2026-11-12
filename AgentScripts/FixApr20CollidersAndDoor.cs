#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.SceneManagement;

/// <summary>
/// Adds MeshColliders to kitbash ProBuilder shells and widens the Hub east door aperture.
/// </summary>
public static class FixApr20CollidersAndDoor
{
    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/Hub.unity",
        "Assets/Scenes/Gameplay/Rooms/Gap.unity",
        "Assets/Scenes/Gameplay/Rooms/Horde_01.unity",
        "Assets/Scenes/Gameplay/Rooms/Horde_02.unity",
        "Assets/Scenes/Gameplay/Rooms/Horde_03.unity",
        "Assets/Scenes/Gameplay/Rooms/Elite.unity",
        "Assets/Scenes/Gameplay/Rooms/Shop.unity",
        "Assets/Scenes/Gameplay/Rooms/Boss.unity",
    };

    private const float DoorWidth = 3f;
    private const float DoorHeight = 3f;
    private const int PlayDepthZ = 5;
    private const int CeilingHeight = 6;

    public static string Run()
    {
        var log = new StringBuilder();
        foreach (var path in ScenePaths)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var colliderCount = EnsureMeshColliders(scene);
            var doorFixed = false;
            if (path.EndsWith("Hub.unity"))
            {
                doorFixed = RebuildHubEastDoor(scene);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine($"{path}: colliders+={colliderCount} doorFixed={doorFixed}");
        }

        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    private static int EnsureMeshColliders(Scene scene)
    {
        var added = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var pb in root.GetComponentsInChildren<ProBuilderMesh>(true))
            {
                var go = pb.gameObject;
                var mf = go.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null)
                {
                    continue;
                }

                var mc = go.GetComponent<MeshCollider>();
                if (mc == null)
                {
                    mc = go.AddComponent<MeshCollider>();
                    added++;
                }

                mc.convex = false;
                mc.sharedMesh = mf.sharedMesh;
            }
        }

        return added;
    }

    private static bool RebuildHubEastDoor(Scene scene)
    {
        Transform shell = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            var found = root.transform.Find("Shell");
            if (found == null && root.name == "Hub")
            {
                found = root.transform.Find("Shell");
            }

            if (found != null)
            {
                shell = found;
                break;
            }

            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Shell")
                {
                    shell = t;
                    break;
                }
            }

            if (shell != null)
            {
                break;
            }
        }

        if (shell == null)
        {
            return false;
        }

        // Remove old east wall pieces (aperture or solid).
        foreach (var child in shell.GetComponentsInChildren<Transform>(true))
        {
            if (child == shell)
            {
                continue;
            }

            if (child.name.StartsWith("Wall_East"))
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }

        var x = 9.5f; // hubWidth 18 → halfW + 0.5
        var aboveDoorCenterY = (DoorHeight + CeilingHeight) * 0.5f + 0.5f;
        var aboveHeight = CeilingHeight - DoorHeight + 1f;
        CreateCube(shell, "Wall_East_Top", new Vector3(x, aboveDoorCenterY, 0f),
            new Vector3(1f, aboveHeight, PlayDepthZ));

        var sillCenterY = DoorHeight * 0.5f;
        var sideDepth = (PlayDepthZ - DoorWidth) * 0.5f;
        var sideZ = (PlayDepthZ * 0.5f) - (sideDepth * 0.5f);
        CreateCube(shell, "Wall_East_SideA", new Vector3(x, sillCenterY, sideZ),
            new Vector3(1f, DoorHeight, sideDepth));
        CreateCube(shell, "Wall_East_SideB", new Vector3(x, sillCenterY, -sideZ),
            new Vector3(1f, DoorHeight, sideDepth));

        return true;
    }

    private static void CreateCube(Transform parent, string name, Vector3 position, Vector3 size)
    {
        var mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
        var go = mesh.gameObject;
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;

        var defaultMat = BuiltinMaterials.defaultMaterial;
        if (defaultMat != null)
        {
            foreach (var face in mesh.faces)
            {
                face.material = defaultMat;
            }

            mesh.Refresh();
        }

        var mf = go.GetComponent<MeshFilter>();
        var mc = go.AddComponent<MeshCollider>();
        mc.convex = false;
        mc.sharedMesh = mf != null ? mf.sharedMesh : null;
    }
}
#endif
