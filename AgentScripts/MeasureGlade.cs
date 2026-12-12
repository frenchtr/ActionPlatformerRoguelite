using System.Text;
using UnityEditor;
using UnityEngine;

public static class MeasureGlade
{
    static readonly string[] Names =
    {
        "SM_Env_Footpath_01",
        "SM_Env_Footpath_02",
        "SM_Env_Footpath_Stone_01",
        "SM_Env_Skydome_01",
        "SM_Env_Tree_Small_01",
        "SM_Env_Tree_Small_02",
        "SM_Env_Ground_Grass_01",
        "SM_Env_Mushroom_Small_Group_01",
        "SM_Prop_Crystal_02",
        "SM_Prop_Crystal_05",
    };

    public static string All()
    {
        var report = new StringBuilder();
        foreach (var name in Names)
        {
            string path = null;
            foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab"))
            {
                var candidate = AssetDatabase.GUIDToAssetPath(guid);
                if (!candidate.EndsWith("/" + name + ".prefab"))
                {
                    continue;
                }

                if (candidate.Contains("Enchanted_Forest") || candidate.Contains("PolygonElvenRealm"))
                {
                    path = candidate;
                    if (candidate.Contains("Enchanted_Forest") || name.Contains("Foot") || name.Contains("Sky"))
                    {
                        if (candidate.Contains(name.Contains("Tree") || name.Contains("Grass") || name.Contains("Mushroom") || name.Contains("Crystal") ? "Enchanted_Forest" : "PolygonElvenRealm"))
                        {
                            break;
                        }
                    }
                }
            }

            if (path == null)
            {
                report.AppendLine("MISSING " + name);
                continue;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var renderers = instance.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            report.AppendLine(name + " size=" + bounds.size.ToString("F2") + " min=" + bounds.min.ToString("F2") + " max=" + bounds.max.ToString("F2") + " " + path);
            Object.DestroyImmediate(instance);
        }

        return report.ToString();
    }
}
