using System.Text;
using UnityEditor;
using UnityEngine;

public static class MeasureJoints
{
    static readonly string[] Names =
    {
        "SM_Bld_Beam_01",
        "SM_Bld_Beam_02",
        "SM_Bld_Beam_Cap_01",
        "SM_Bld_Ceiling_01",
        "SM_Bld_Base_Ceiling_01",
        "SM_Bld_Base_Wall_01",
        "SM_Bld_Base_Wall_Half_01",
        "SM_Bld_Base_Wall_Half_02",
        "SM_Bld_Base_Wall_Quarter_01",
        "SM_Bld_Base_Pillar_01",
        "SM_Bld_Base_Pillar_02",
        "SM_Bld_Trim_01",
        "SM_Bld_Trim_02",
        "SM_Bld_Trim_03",
        "SM_Bld_Buttress_01",
        "SM_Bld_Buttress_Pillar_01",
        "SM_Bld_Gates_Cemetary_02",
        "SM_Prop_Altar_Table_01",
        "SM_Prop_Tabernacle_01",
        "SM_Prop_Pew_01",
        "SM_Prop_Pew_Large_01",
        "SM_Prop_Bell_01",
        "SM_Prop_Torch_01",
        "SM_Prop_Torch_02",
        "SM_Prop_Candle_Wall_01",
        "SM_Prop_Crate_01",
        "SM_Prop_Crate_02",
        "SM_Prop_Chest_01",
        "SM_Prop_Rug_01",
        "SM_Prop_Rug_02",
        "SM_Prop_Bookshelf_Double_01",
        "SM_Prop_Rack_Weapon_01",
        "SM_Prop_Table_01",
        "SM_Prop_Table_Small_01",
        "SM_Prop_Counter_Bar_01",
        "SM_Prop_Holy_Water_01",
        "SM_Prop_Barrel_01",
        "SM_Prop_Barrel_Open_01",
        "SM_Prop_Flag_Dark_01",
        "SM_Prop_Chair_01",
        "SM_Prop_Stool_Bar_01",
        "SM_Wep_Shield_01",
        "SM_Wep_Sword_01",
        "SM_Wep_Axe_01",
        "SM_Wep_Staff_01",
        "SM_Wep_Crossbow_01",
        "SM_Prop_Book_01",
        "SM_Prop_Bottle_01",
        "SM_Prop_Candle_01",
        "SM_Prop_Lantern_01",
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
            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            report.AppendLine(
                name
                + " size=" + bounds.size.ToString("F2")
                + " min=" + bounds.min.ToString("F2")
                + " max=" + bounds.max.ToString("F2"));

            if (name.Contains("Gates"))
            {
                foreach (var transform in instance.GetComponentsInChildren<Transform>())
                {
                    if (transform == instance.transform)
                    {
                        continue;
                    }

                    report.AppendLine(
                        "  " + transform.name
                        + " local=" + transform.localPosition.ToString("F2")
                        + " parent=" + transform.parent.name);
                }
            }

            Object.DestroyImmediate(instance);
        }

        return report.ToString();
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
