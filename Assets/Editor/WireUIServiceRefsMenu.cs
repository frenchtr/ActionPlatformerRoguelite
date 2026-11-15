using UnityEditor;
using UnityEngine;

/// <summary>
/// Batchmode entry for wiring the shared UI Service asset.
/// </summary>
public static class WireUIServiceRefsMenu
{
    public static void Run()
    {
        var result = WireUIServiceRefs.Run();
        Debug.Log($"[WireUIServiceRefsMenu] {result}");
        EditorApplication.Exit(0);
    }
}
