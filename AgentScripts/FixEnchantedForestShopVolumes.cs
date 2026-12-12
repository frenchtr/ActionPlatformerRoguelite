using System.Text;
using UnityEditor;
using UnityEngine;

// Shop kitbash is already playable (Travis replaced ProBuilder with EnchantedForestShop),
// but Enter was left at 20×8×8 while couplers sit at ±60 — Room.PlayerEntered never spans
// the seam. Expand Enter/Approach to Gate/Crossroads seam volumes (X≥120, Z≥24).
// Uses only UnityEngine types so script run works while the game assembly is blocked on
// missing Input System builtins in this Editor.
public static class FixEnchantedForestShopVolumes
{
    const string PrefabPath = "Assets/Scenes/SyntyKitbash/EnchantedForestShop.prefab";
    const float EnterX = 120f;
    const float EnterY = 10f;
    const float EnterZ = 24f;

    public static string All()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var report = new StringBuilder();
            var enter = FindNamed(root.transform, "EnterTrigger") ?? FindNamed(root.transform, "Enter");
            var approach = FindNamed(root.transform, "ApproachTrigger")
                           ?? FindNamed(root.transform, "Approach");
            if (enter == null || approach == null)
            {
                return "FAIL missing Enter/Approach on " + PrefabPath;
            }

            var beforeEnter = Describe(enter);
            var beforeApproach = Describe(approach);
            ApplyVolume(enter, EnterX, EnterY, EnterZ);
            ApplyVolume(approach, EnterX, EnterY, EnterZ);

            var previous = FindNamed(root.transform, "PreviousRoom");
            var next = FindNamed(root.transform, "NextRoom");
            var counter = FindNamed(root.transform, "ShopCounterTrigger");
            var gates = root.transform.Find("Gates");

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            report.Append("prefab=").Append(PrefabPath);
            report.Append(" beforeEnter=").Append(beforeEnter);
            report.Append(" beforeApproach=").Append(beforeApproach);
            report.Append(" afterEnter=").Append(Describe(enter));
            report.Append(" afterApproach=").Append(Describe(approach));
            report.Append(" west=").Append(previous != null ? previous.localPosition.x.ToString() : "null");
            report.Append(" east=").Append(next != null ? next.localPosition.x.ToString() : "null");
            report.Append(" shopCounter=").Append(counter != null ? counter.name : "null");
            report.Append(" gatesActive=").Append(gates != null && gates.gameObject.activeSelf);
            return report.ToString();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static string Describe(Transform volume)
    {
        var box = volume.GetComponent<BoxCollider>();
        if (box == null)
        {
            return volume.name + ":nobox";
        }

        return volume.name + ":" + box.size.x + "x" + box.size.y + "x" + box.size.z
               + "@" + volume.localPosition.x + "," + volume.localPosition.y + "," + volume.localPosition.z;
    }

    static void ApplyVolume(Transform volume, float x, float y, float z)
    {
        volume.localPosition = Vector3.zero;
        volume.localRotation = Quaternion.identity;
        volume.localScale = Vector3.one;
        var box = volume.GetComponent<BoxCollider>();
        if (box == null)
        {
            box = volume.gameObject.AddComponent<BoxCollider>();
        }

        box.isTrigger = true;
        box.size = new Vector3(x, y, z);
        box.center = new Vector3(0f, y * 0.5f, 0f);
    }

    static Transform FindNamed(Transform parent, string name)
    {
        if (parent.name == name)
        {
            return parent;
        }

        for (var i = 0; i < parent.childCount; i++)
        {
            var found = FindNamed(parent.GetChild(i), name);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }
}
