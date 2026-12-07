using UnityEditor;
using UnityEngine;

public static class Apr77WireUiInputModuleMenu
{
    [MenuItem("Tools/APR/APR-77 Wire UI Input Module")]
    public static void Run()
    {
        var result = Apr77WireUiInputModule.Run();
        Debug.Log($"[Apr77WireUiInputModuleMenu] {result}");
    }
}
