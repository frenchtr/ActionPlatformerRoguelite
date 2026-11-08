using TravisRFrench.ActionPlatformerRoguelite.Runtime.Arena;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds invisible kill planes around FirstArenaLevel (bottom + four sides).
/// </summary>
public static class WireArenaKillPlanes
{
    private const string ArenaPrefabPath = "Assets/Runtime/Arena/FirstArenaLevel.prefab";

    public static string Run()
    {
        var root = PrefabUtility.LoadPrefabContents(ArenaPrefabPath);
        try
        {
            var existing = root.transform.Find("KillPlanes");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            var folder = new GameObject("KillPlanes");
            folder.transform.SetParent(root.transform, false);

            // Arena playable roughly x±18, z±7, floor top y=0.
            CreatePlane(folder.transform, "Kill_Bottom", new Vector3(0f, -8f, 0f), new Vector3(80f, 10f, 40f));
            CreatePlane(folder.transform, "Kill_Left", new Vector3(-28f, 8f, 0f), new Vector3(12f, 40f, 40f));
            CreatePlane(folder.transform, "Kill_Right", new Vector3(28f, 8f, 0f), new Vector3(12f, 40f, 40f));
            CreatePlane(folder.transform, "Kill_Back", new Vector3(0f, 8f, 22f), new Vector3(80f, 40f, 12f));
            CreatePlane(folder.transform, "Kill_Front", new Vector3(0f, 8f, -22f), new Vector3(80f, 40f, 12f));

            PrefabUtility.SaveAsPrefabAsset(root, ArenaPrefabPath);
            return "Added KillPlanes (Bottom/Left/Right/Back/Front) to FirstArenaLevel";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void CreatePlane(Transform parent, string name, Vector3 localPos, Vector3 size)
    {
        var go = new GameObject(name, typeof(BoxCollider), typeof(KillPlane));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.layer = 0;

        var box = go.GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = size;
        box.center = Vector3.zero;

        var kill = go.GetComponent<KillPlane>();
        var so = new SerializedObject(kill);
        so.FindProperty("box").objectReferenceValue = box;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
