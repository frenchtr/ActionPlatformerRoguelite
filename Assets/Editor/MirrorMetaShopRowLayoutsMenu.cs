using UnityEditor;
using UnityEngine;

/// <summary>
/// Batchmode entry that mirrors MetaShop Row0 layout onto Row1/Row2.
/// </summary>
public static class MirrorMetaShopRowLayoutsMenu
{
    public static void Run()
    {
        var result = MirrorMetaShopRowLayouts.Run();
        Debug.Log($"[MirrorMetaShopRowLayoutsMenu] {result}");
        EditorApplication.Exit(0);
    }
}
