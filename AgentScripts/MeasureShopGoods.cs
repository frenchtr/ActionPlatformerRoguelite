using System.Text;
using UnityEditor;
using UnityEngine;

public static class MeasureShopGoods
{
    static readonly string[] Names =
    {
        "SM_Wep_Shield_01",
        "SM_Wep_Sword_01",
        "SM_Wep_Sword_02",
        "SM_Wep_Axe_01",
        "SM_Wep_Crossbow_01",
        "SM_Wep_Mace_01",
        "SM_Wep_Staff_01",
        "SM_Prop_Bottle_02",
        "SM_Prop_Shelf_01",
        "SM_Prop_Holy_Water_01",
        "SM_Prop_Rack_Weapon_01",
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
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var hasBounds = false;
            var bounds = new Bounds();
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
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

            report.AppendLine(name + " size=" + Format(bounds.size) + " min=" + Format(bounds.min) + " max=" + Format(bounds.max));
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

    static string Format(Vector3 value)
    {
        return value.x.ToString("0.00") + "," + value.y.ToString("0.00") + "," + value.z.ToString("0.00");
    }
}
