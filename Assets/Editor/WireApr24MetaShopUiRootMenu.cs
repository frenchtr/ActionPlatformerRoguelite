using UnityEditor;
using UnityEngine;

/// <summary>
/// Batchmode entry for wiring MetaShop into UIRoot (APR-24 Hub chrome).
/// </summary>
public static class WireApr24MetaShopUiRootMenu
{
    public static void Run()
    {
        var result = WireApr24MetaShopUiRoot.Run();
        Debug.Log($"[WireApr24MetaShopUiRootMenu] {result}");
        EditorApplication.Exit(0);
    }
}
