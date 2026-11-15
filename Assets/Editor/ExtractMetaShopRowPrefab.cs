using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Saves MetaShop Row0 as MetaShopRow.prefab with MetaShopRowView wired, clears inline rows,
/// and points MetaShopView at the prefab + Content parent for runtime instantiation.
/// </summary>
public static class ExtractMetaShopRowPrefab
{
    private const string MetaShopPrefabPath = "Assets/Runtime/UI/Hub/MetaShop/MetaShop.prefab";
    private const string RowPrefabPath = "Assets/Runtime/UI/Hub/MetaShop/MetaShopRow.prefab";

    public static string Run()
    {
        var shopRoot = PrefabUtility.LoadPrefabContents(MetaShopPrefabPath);
        try
        {
            var content = FindDeep(shopRoot.transform, "Content");
            if (content == null)
            {
                throw new System.InvalidOperationException("Content not found under MetaShop.");
            }

            var row0 = content.Find("Row0");
            if (row0 == null)
            {
                throw new System.InvalidOperationException("Row0 not found under Content.");
            }

            var rowPrefabRoot = Object.Instantiate(row0.gameObject);
            rowPrefabRoot.name = "MetaShopRow";
            var rowView = rowPrefabRoot.GetComponent<MetaShopRowView>();
            if (rowView == null)
            {
                rowView = rowPrefabRoot.AddComponent<MetaShopRowView>();
            }

            WireRowView(rowView, rowPrefabRoot.transform);

            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(RowPrefabPath);
            GameObject saved;
            if (existing != null)
            {
                saved = PrefabUtility.SaveAsPrefabAsset(rowPrefabRoot, RowPrefabPath);
            }
            else
            {
                saved = PrefabUtility.SaveAsPrefabAsset(rowPrefabRoot, RowPrefabPath);
            }

            Object.DestroyImmediate(rowPrefabRoot);

            var toDelete = new List<GameObject>();
            for (var i = 0; i < content.childCount; i++)
            {
                var child = content.GetChild(i);
                if (child.name.StartsWith("Row", System.StringComparison.Ordinal))
                {
                    toDelete.Add(child.gameObject);
                }
            }

            foreach (var go in toDelete)
            {
                Object.DestroyImmediate(go);
            }

            var view = shopRoot.GetComponent<MetaShopView>()
                ?? shopRoot.GetComponentInChildren<MetaShopView>(true);
            if (view == null)
            {
                throw new System.InvalidOperationException("MetaShopView not found.");
            }

            var rowPrefabView = saved.GetComponent<MetaShopRowView>();
            var viewSo = new SerializedObject(view);
            viewSo.FindProperty("rowPrefab").objectReferenceValue = rowPrefabView;
            viewSo.FindProperty("rowsParent").objectReferenceValue = content;
            var legacyRows = viewSo.FindProperty("rows");
            if (legacyRows != null && legacyRows.isArray)
            {
                legacyRows.arraySize = 0;
            }

            viewSo.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(shopRoot, MetaShopPrefabPath);
            AssetDatabase.SaveAssets();
            return $"Extracted {RowPrefabPath}; MetaShop Content cleared and view wired for instantiate.";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(shopRoot);
        }
    }

    private static void WireRowView(MetaShopRowView view, Transform root)
    {
        var so = new SerializedObject(view);
        so.FindProperty("titleText").objectReferenceValue =
            FindTmp(root, "Title");
        so.FindProperty("descriptionText").objectReferenceValue =
            FindTmp(root, "Description");
        so.FindProperty("costText").objectReferenceValue =
            FindTmp(root, "Cost");
        so.FindProperty("statusText").objectReferenceValue =
            FindTmp(root, "Status");

        var buy = FindDeep(root, "Buy");
        so.FindProperty("buyButton").objectReferenceValue =
            buy != null ? buy.GetComponent<Button>() : null;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static TextMeshProUGUI FindTmp(Transform root, string name)
    {
        var t = FindDeep(root, name);
        return t != null ? t.GetComponent<TextMeshProUGUI>() : null;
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
