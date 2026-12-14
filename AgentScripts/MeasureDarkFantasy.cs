using System.Text;
using UnityEditor;
using UnityEngine;

public static class MeasureDarkFantasy
{
    static readonly string[] Names =
    {
        "SM_Bld_Base_Wall_01",
        "SM_Bld_Base_Wall_Half_01",
        "SM_Bld_Base_Wall_Corner_01",
        "SM_Bld_Base_Wall_Door_01",
        "SM_Bld_Base_Wall_Window_01",
        "SM_Bld_Base_Floor_01",
        "SM_Bld_Base_Floor_Half_01",
        "SM_Bld_Base_Pillar_01",
        "SM_Bld_Base_Roof_Straight_01",
        "SM_Bld_Beam_01",
        "SM_Bld_Beam_02",
        "SM_Prop_Counter_Bar_01",
        "SM_Prop_Bookshelf_01",
        "SM_Prop_Bookshelf_Double_01",
        "SM_Prop_Shelf_01",
        "SM_Prop_Table_01",
        "SM_Prop_Table_Small_01",
        "SM_Prop_Barrel_01",
        "SM_Prop_Crate_01",
        "SM_Prop_Rug_01",
        "SM_Prop_Rug_02",
        "SM_Prop_Chandelier_01",
        "SM_Prop_Candelabra_01",
        "SM_Prop_Chest_01",
        "SM_Prop_Stool_Bar_01",
        "SM_Prop_Weapon_Rack_01",
        "SM_Prop_Rack_Weapon_01",
        "SM_Prop_Flag_Dark_01",
        "SM_Prop_Lantern_01",
        "SM_Prop_Lamp_Hanging_01",
        "SM_Bld_Archway_01",
        "SM_Bld_Arch_01",
    };

    public static string All()
    {
        var report = new StringBuilder();
        foreach (var name in Names)
        {
            var guids = AssetDatabase.FindAssets(name + " t:Prefab");
            string path = null;
            foreach (var guid in guids)
            {
                var candidate = AssetDatabase.GUIDToAssetPath(guid);
                if (candidate.EndsWith("/" + name + ".prefab")
                    && candidate.Contains("PolygonDarkFantasy"))
                {
                    path = candidate;
                    break;
                }
            }

            if (path == null)
            {
                report.AppendLine("MISSING " + name);
                continue;
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var renderers = instance.GetComponentsInChildren<Renderer>();
            var hasBounds = false;
            var bounds = new Bounds();
            foreach (var renderer in renderers)
            {
                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            report.AppendLine(
                name
                + " size=" + Format(bounds.size)
                + " min=" + Format(bounds.min)
                + " max=" + Format(bounds.max)
                + " renderers=" + renderers.Length);
            Object.DestroyImmediate(instance);
        }

        return report.ToString();
    }

    static string Format(Vector3 value)
    {
        return value.x.ToString("0.00") + "," + value.y.ToString("0.00") + "," + value.z.ToString("0.00");
    }
}
