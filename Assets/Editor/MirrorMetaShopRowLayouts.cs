using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mirrors Row0's nested LayoutGroup structure onto Row1 and Row2 in MetaShop.prefab.
/// Row0 pattern: VerticalLayoutGroup row → HorizontalLayoutGroup "Title and Cost" /
/// "Description and Status" → Buy with LayoutElement.
/// </summary>
public static class MirrorMetaShopRowLayouts
{
    private const string PrefabPath = "Assets/Runtime/UI/Hub/MetaShop/MetaShop.prefab";

    public static string Run()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var content = FindDeep(root.transform, "Content");
            if (content == null)
            {
                throw new System.InvalidOperationException("Content not found under MetaShop prefab.");
            }

            var row0 = content.Find("Row0");
            if (row0 == null)
            {
                throw new System.InvalidOperationException("Row0 not found under Content.");
            }

            EnsureRowMatchesTemplate(row0, content.Find("Row1"), "Row1");
            EnsureRowMatchesTemplate(row0, content.Find("Row2"), "Row2");

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            return "Mirrored Row0 nested LayoutGroup structure onto Row1 and Row2.";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void EnsureRowMatchesTemplate(Transform template, Transform row, string label)
    {
        if (row == null)
        {
            throw new System.InvalidOperationException($"{label} not found under Content.");
        }

        // Already rebuilt (has Title and Cost child) — just sync component settings.
        if (row.Find("Title and Cost") != null)
        {
            CopyRowLayoutComponents(template, row);
            CopyNestedGroupSettings(template, row);
            return;
        }

        var title = RequireChild(row, "Title");
        var description = RequireChild(row, "Description");
        var cost = RequireChild(row, "Cost");
        var status = RequireChild(row, "Status");
        var buy = RequireChild(row, "Buy");

        CopyRowLayoutComponents(template, row);

        var titleAndCost = CreateGroup("Title and Cost", row);
        CopyGroupSettings(template.Find("Title and Cost"), titleAndCost, flexibleHeight: 0f);

        var descriptionAndStatus = CreateGroup("Description and Status", row);
        CopyGroupSettings(template.Find("Description and Status"), descriptionAndStatus, flexibleHeight: 1f);

        title.SetParent(titleAndCost, false);
        cost.SetParent(titleAndCost, false);
        description.SetParent(descriptionAndStatus, false);
        status.SetParent(descriptionAndStatus, false);

        ResetForLayout(title as RectTransform);
        ResetForLayout(cost as RectTransform);
        ResetForLayout(description as RectTransform);
        ResetForLayout(status as RectTransform);
        ResetForLayout(buy as RectTransform);

        buy.SetAsLastSibling();
        EnsureBuyLayoutElement(template.Find("Buy"), buy);

        titleAndCost.SetSiblingIndex(0);
        descriptionAndStatus.SetSiblingIndex(1);
        buy.SetSiblingIndex(2);
    }

    private static void CopyRowLayoutComponents(Transform template, Transform row)
    {
        var srcVlg = template.GetComponent<VerticalLayoutGroup>();
        var dstVlg = row.GetComponent<VerticalLayoutGroup>();
        if (dstVlg == null)
        {
            dstVlg = row.gameObject.AddComponent<VerticalLayoutGroup>();
        }

        if (srcVlg != null)
        {
            EditorUtility.CopySerialized(srcVlg, dstVlg);
        }
        else
        {
            dstVlg.padding = new RectOffset(0, 0, 0, 0);
            dstVlg.spacing = 4f;
            dstVlg.childAlignment = TextAnchor.UpperLeft;
            dstVlg.childControlWidth = true;
            dstVlg.childControlHeight = true;
            dstVlg.childForceExpandWidth = false;
            dstVlg.childForceExpandHeight = false;
            dstVlg.childScaleWidth = false;
            dstVlg.childScaleHeight = false;
        }

        var srcLe = template.GetComponent<LayoutElement>();
        var dstLe = row.GetComponent<LayoutElement>();
        if (dstLe == null)
        {
            dstLe = row.gameObject.AddComponent<LayoutElement>();
        }

        if (srcLe != null)
        {
            EditorUtility.CopySerialized(srcLe, dstLe);
        }

        ResetForLayout(row as RectTransform);
        var templateRt = template as RectTransform;
        var rowRt = row as RectTransform;
        if (templateRt != null && rowRt != null)
        {
            rowRt.pivot = templateRt.pivot;
        }
    }

    private static Transform CreateGroup(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(LayoutElement), typeof(HorizontalLayoutGroup));
        go.transform.SetParent(parent, false);
        ResetForLayout(go.transform as RectTransform);
        return go.transform;
    }

    private static void CopyGroupSettings(Transform templateGroup, Transform dst, float flexibleHeight)
    {
        if (templateGroup != null)
        {
            var srcLe = templateGroup.GetComponent<LayoutElement>();
            var dstLe = dst.GetComponent<LayoutElement>();
            if (srcLe != null && dstLe != null)
            {
                EditorUtility.CopySerialized(srcLe, dstLe);
            }

            var srcHlg = templateGroup.GetComponent<HorizontalLayoutGroup>();
            var dstHlg = dst.GetComponent<HorizontalLayoutGroup>();
            if (srcHlg != null && dstHlg != null)
            {
                EditorUtility.CopySerialized(srcHlg, dstHlg);
            }

            var srcRt = templateGroup as RectTransform;
            var dstRt = dst as RectTransform;
            if (srcRt != null && dstRt != null)
            {
                dstRt.pivot = srcRt.pivot;
            }

            return;
        }

        var le = dst.GetComponent<LayoutElement>();
        le.flexibleWidth = 1f;
        le.flexibleHeight = flexibleHeight;
        le.layoutPriority = 1;

        var hlg = dst.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(0, 0, 0, 0);
        hlg.spacing = 0f;
        hlg.childAlignment = TextAnchor.UpperLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;
        hlg.childScaleWidth = false;
        hlg.childScaleHeight = false;
    }

    private static void CopyNestedGroupSettings(Transform template, Transform row)
    {
        CopyGroupSettings(template.Find("Title and Cost"), row.Find("Title and Cost"), 0f);
        CopyGroupSettings(template.Find("Description and Status"), row.Find("Description and Status"), 1f);
        EnsureBuyLayoutElement(template.Find("Buy"), row.Find("Buy"));
    }

    private static void EnsureBuyLayoutElement(Transform templateBuy, Transform buy)
    {
        if (buy == null)
        {
            return;
        }

        var dstLe = buy.GetComponent<LayoutElement>();
        if (dstLe == null)
        {
            dstLe = buy.gameObject.AddComponent<LayoutElement>();
        }

        var srcLe = templateBuy != null ? templateBuy.GetComponent<LayoutElement>() : null;
        if (srcLe != null)
        {
            EditorUtility.CopySerialized(srcLe, dstLe);
        }
        else
        {
            dstLe.preferredHeight = 40f;
            dstLe.flexibleWidth = 1f;
            dstLe.flexibleHeight = 0f;
            dstLe.layoutPriority = 1;
        }
    }

    private static void ResetForLayout(RectTransform rt)
    {
        if (rt == null)
        {
            return;
        }

        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }

    private static Transform RequireChild(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child == null)
        {
            throw new System.InvalidOperationException($"{parent.name} is missing child '{name}'.");
        }

        return child;
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name)
        {
            return root;
        }

        for (var i = 0; i < root.childCount; i++)
        {
            var found = FindDeep(root.GetChild(i), name);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }
}
