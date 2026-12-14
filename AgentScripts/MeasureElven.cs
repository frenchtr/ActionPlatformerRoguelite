using System.Text;
using UnityEditor;
using UnityEngine;

public static class MeasureElven
{
    static readonly string[] Names =
    {
        "SM_Bld_Base_Wall_01",
        "SM_Bld_Base_Wall_Half_01",
        "SM_Bld_Base_Wall_Half_02",
        "SM_Bld_Base_Wall_Quarter_01",
        "SM_Bld_Base_Floor_01",
        "SM_Bld_Base_Wall_Window_01",
        "SM_Bld_Base_Wall_Door_Double_01",
        "SM_Bld_Base_Wall_Door_Double_Large_01",
        "SM_Bld_Wall_Doorway_Double_01",
        "SM_Bld_Wall_Doorway_01",
        "SM_Bld_Door_01",
        "SM_Bld_Door_02",
        "SM_Bld_Double_Door_Left_01",
        "SM_Bld_Double_Door_Right_01",
        "SM_Bld_Wall_01",
        "SM_Bld_Wall_Beam_01",
        "SM_Bld_Wall_Beam_02",
        "SM_Bld_SupportBeam_Large_01",
        "SM_Bld_Pillar_01",
        "SM_Bld_Base_Pillar_01",
        "SM_Prop_Table_01",
        "SM_Prop_Table_02",
        "SM_Prop_Desk_01",
        "SM_Prop_Shelf_01",
        "SM_Prop_Shelf_02",
        "SM_Prop_Distiller_01",
        "SM_Prop_Cabinet_01",
        "SM_Prop_Chandelier_01",
        "SM_Prop_Rug_02",
        "SM_Prop_Chair_01",
        "SM_Item_Elixir_01",
        "SM_Item_Elixir_Holder_01",
        "SM_Item_Spellbook_Open_01",
        "SM_Item_Spellbook_01",
        "SM_Item_Glass_01",
        "SM_Chr_Priestess_Female_01",
        "SM_Chr_Scholar_Male_01",
        "SM_Chr_Commoner_Female_01",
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
                report.AppendLine(name + " NO RENDERER");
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
                + " max=" + bounds.max.ToString("F2"));

            if (name.Contains("Door"))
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

            if (candidate.Contains("PolygonElvenRealm"))
            {
                return candidate;
            }

            fallback ??= candidate;
        }

        return fallback;
    }
}
