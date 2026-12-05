#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Batchmode entry for APR-109 RoomClearedBanner wiring.
/// </summary>
public static class Apr109WireRoomClearedBannerMenu
{
    public static void RunFromBatch()
    {
        var result = Apr109WireRoomClearedBanner.Run();
        Debug.Log($"[Apr109WireRoomClearedBanner]\n{result}");
        if (result.StartsWith("FAIL"))
        {
            EditorApplication.Exit(1);
            return;
        }

        EditorApplication.Exit(0);
    }
}
#endif
