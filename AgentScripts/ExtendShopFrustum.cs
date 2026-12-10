using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ExtendShopFrustum
{
    const float Module = 2.5f;
    const float Storey = 3.01f;
    const float HalfWidth = 10f;
    const float CeilingY = 6.02f;

    public static string All()
    {
        var shop = GameObject.Find("DarkFantasyShop");
        if (shop == null)
        {
            return "ABORT missing DarkFantasyShop";
        }

        var shell = shop.transform.Find("Shell");
        if (shell == null)
        {
            shell = shop.transform;
        }

        var nearEdge = -17.5f;
        var bays = 0;
        for (var z = nearEdge; z < -5f; z += Module)
        {
            for (var i = 0; i < 8; i++)
            {
                var x = -HalfWidth + (i + 1) * Module;
                Place("SM_Bld_Base_Floor_01", new Vector3(x, 0f, z), Vector3.zero, shell);
                Place("SM_Bld_Base_Floor_01", new Vector3(x, CeilingY, z + Module), new Vector3(180f, 0f, 0f), shell);
            }

            Place("SM_Bld_Base_Wall_01", new Vector3(-HalfWidth, 0f, z), new Vector3(0f, 90f, 0f), shell);
            Place("SM_Bld_Base_Wall_01", new Vector3(-HalfWidth, Storey, z), new Vector3(0f, 90f, 0f), shell);
            Place("SM_Bld_Base_Wall_01", new Vector3(HalfWidth, 0f, z + Module), new Vector3(0f, -90f, 0f), shell);
            Place("SM_Bld_Base_Wall_01", new Vector3(HalfWidth, Storey, z + Module), new Vector3(0f, -90f, 0f), shell);

            foreach (var x in new[] { -5f, 0f, 5f, 10f })
            {
                Place("SM_Bld_Beam_02", new Vector3(x, 5.7f, z + 1.25f), Vector3.zero, shell);
            }

            bays++;
        }

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "extended bays=" + bays + " nearEdge=" + nearEdge;
    }

    static GameObject Place(string name, Vector3 position, Vector3 euler, Transform parent)
    {
        var path = Find(name);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.SetParent(parent, false);
        instance.transform.SetPositionAndRotation(position, Quaternion.Euler(euler));
        return instance;
    }

    static string Find(string name)
    {
        foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab"))
        {
            var candidate = AssetDatabase.GUIDToAssetPath(guid);
            if (candidate.EndsWith("/" + name + ".prefab") && candidate.Contains("PolygonDarkFantasy"))
            {
                return candidate;
            }
        }

        return null;
    }
}
