using System.Text;
using UnityEditor;
using UnityEngine;

public static class MeasureForest
{
    static readonly string[] Names =
    {
        "SM_Env_Tree_Giant_01",
        "SM_Env_Tree_Giant_02",
        "SM_Env_Tree_Large_01",
        "SM_Env_Tree_Medium_01",
        "SM_Env_Tree_House_01",
        "SM_Env_Tree_Portal_01",
        "SM_Env_Tree_Trunk_01",
        "SM_Env_Tree_Trunk_02",
        "SM_Env_Branch_01",
        "SM_Env_Branch_02",
        "SM_Env_Branch_03",
        "SM_Env_Branch_04",
        "SM_Env_Ground_Grass_Flat_01",
        "SM_Env_Ground_Grass_Round_01",
        "SM_Env_Moss_Lumps_01",
        "SM_Env_Log_01",
        "SM_Env_Log_02",
        "SM_Env_Log_03",
        "SM_Env_Roots_Large_01",
        "SM_Env_Roots_Low_01",
        "SM_Env_Dirt_Cliff_01",
        "SM_Prop_Archway_01",
        "SM_Prop_Portal_01",
        "SM_Prop_Ruins_01",
        "SM_Prop_Ruins_02",
        "SM_Prop_Ruins_03",
        "SM_Prop_Ruins_04",
        "SM_Prop_Table_01",
        "SM_Prop_Chair_01",
        "SM_Prop_Crystal_01",
        "SM_Prop_Crystal_04",
        "SM_Prop_Crystal_08",
        "SM_Prop_Geode_01",
        "SM_Prop_Geode_02",
        "SM_Prop_Lantern_01",
        "SM_Prop_Lantern_Stand_01",
        "SM_Prop_Lantern_Stand_02",
        "SM_Prop_Lantern_Stand_03",
        "SM_Env_Mushroom_01",
        "SM_Env_Mushroom_03",
        "SM_Env_Mushroom_Cap_01",
        "SM_Env_Mushroom_Small_01",
        "SM_Env_Vines_01",
        "SM_Env_Fern_01",
        "SM_Env_Leaves_01",
        "SM_Bld_HutDoor_01",
        "SM_Env_Door_Large_Wood_01",
        "SM_Env_Door_Large_Wood_02",
    };

    public static string All()
    {
        var report = new StringBuilder();
        foreach (var name in Names)
        {
            var path = Find(name);
            if (path == null)
            {
                report.AppendLine("MISSING " + name);
                continue;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                report.AppendLine(name + " NO RENDERER " + path);
                Object.DestroyImmediate(instance);
                continue;
            }

            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            report.AppendLine(
                name
                + " size=" + bounds.size.ToString("F2")
                + " min=" + bounds.min.ToString("F2")
                + " max=" + bounds.max.ToString("F2")
                + " pack=" + Pack(path));

            if (name.Contains("Portal") || name.Contains("Arch") || name.Contains("Door") || name.Contains("Ruin") || name.Contains("Tree_House"))
            {
                foreach (var transform in instance.GetComponentsInChildren<Transform>())
                {
                    if (transform == instance.transform)
                    {
                        continue;
                    }

                    report.AppendLine("  " + transform.name + " local=" + transform.localPosition.ToString("F2"));
                }
            }

            Object.DestroyImmediate(instance);
        }

        return report.ToString();
    }

    static string Pack(string path)
    {
        if (path.Contains("Enchanted_Forest"))
        {
            return "forest";
        }

        if (path.Contains("PolygonAdventure"))
        {
            return "adventure";
        }

        if (path.Contains("PolygonDungeon"))
        {
            return "dungeon";
        }

        return path;
    }

    static string Find(string name)
    {
        string fallback = null;
        foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab"))
        {
            var candidate = AssetDatabase.GUIDToAssetPath(guid);
            if (!candidate.EndsWith("/" + name + ".prefab"))
            {
                continue;
            }

            if (candidate.Contains("Enchanted_Forest"))
            {
                return candidate;
            }

            fallback ??= candidate;
        }

        return fallback;
    }
}
