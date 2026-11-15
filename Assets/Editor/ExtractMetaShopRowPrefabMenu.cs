using UnityEditor;
using UnityEngine;

/// <summary>
/// Batchmode entry that extracts MetaShop Row0 into a reusable row prefab.
/// </summary>
public static class ExtractMetaShopRowPrefabMenu
{
    public static void Run()
    {
        var result = ExtractMetaShopRowPrefab.Run();
        Debug.Log($"[ExtractMetaShopRowPrefabMenu] {result}");
        EditorApplication.Exit(0);
    }
}
