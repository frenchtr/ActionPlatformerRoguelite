using System.Text;
using UnityEditor;
using UnityEngine;

public static class MeasureRocks
{
    static readonly string[] Names =
    {
        "SM_Env_Dirt_Cliff_01",
        "SM_Env_Dirt_Cliff_02",
        "SM_Env_Dirt_Cliff_03",
        "SM_Env_Dirt_Cliff_05",
        "SM_Env_Dirt_Cliff_08",
        "SM_Env_Rock_Cliff_01",
        "SM_Env_Rock_Cliff_02",
        "SM_Env_Rock_01",
        "SM_Env_Rock_02",
        "SM_Env_Rock_Round_01",
        "SM_Env_Hedge_Bush_01",
        "SM_Env_Hedge_Bush_04",
        "SM_Env_Undergrowth_Fern_01",
        "SM_Env_Roots_Low_01",
        "SM_Env_Roots_Cluster_01",
        "SM_Env_Log_04",
        "SM_Env_Moss_Lumps_01",
        "SM_Env_Ground_Grass_Flat_01",
        "SM_Env_Background_Trees_01",
        "SM_Env_Tree_Large_01",
        "SM_Env_Tree_Large_02",
        "SM_Env_Tree_Giant_01",
        "SM_Env_Branch_01",
        "SM_Env_Branch_02",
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
                    if (name.StartsWith("SM_Env_Dirt") || name.StartsWith("SM_Env_Undergrowth") || name.StartsWith("SM_Env_Roots") || name.StartsWith("SM_Env_Log") || name.StartsWith("SM_Env_Moss") || name.StartsWith("SM_Env_Ground") || name.StartsWith("SM_Env_Fern"))
                    {
                        if (candidate.Contains("Enchanted_Forest"))
                        {
                            break;
                        }
                    }
                    else if (candidate.Contains("PolygonElvenRealm"))
                    {
                        break;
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

            report.AppendLine(name + " size=" + bounds.size.ToString("F2") + " min=" + bounds.min.ToString("F2") + " max=" + bounds.max.ToString("F2"));
            Object.DestroyImmediate(instance);
        }

        return report.ToString();
    }
}
