#if UNITY_EDITOR
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;

/// <summary>
/// After APR-20 lands, patches RoomController clear publish to suppress gold on Shop/Gap auto-clears.
/// Safe no-op when Rooms/RoomController.cs is absent.
/// </summary>
public static class Apr21PatchApr20GoldSuppress
{
    private const string RoomControllerPath = "Assets/Runtime/Rooms/RoomController.cs";

    public static string Run()
    {
        if (!File.Exists(RoomControllerPath))
        {
            return "SKIP: RoomController not present yet (APR-20).";
        }

        var text = File.ReadAllText(RoomControllerPath);
        if (text.Contains("SuppressGoldReward"))
        {
            return "OK: RoomController already sets SuppressGoldReward.";
        }

        const string needle =
            "this.Bus?.Publish(new RoomClearedSignal\n            {\n                RoomId = string.IsNullOrEmpty(this.roomId) ? this.roomType.ToString() : this.roomId,\n            });";

        const string replacement =
            "this.Bus?.Publish(new RoomClearedSignal\n            {\n                RoomId = string.IsNullOrEmpty(this.roomId) ? this.roomType.ToString() : this.roomId,\n                SuppressGoldReward = this.roomType == RoomType.Shop || this.roomType == RoomType.Gap,\n            });";

        if (!text.Contains("RoomClearedSignal"))
        {
            return "FAIL: RoomController missing RoomClearedSignal publish.";
        }

        // Flexible whitespace match
        var pattern = new Regex(
            @"this\.Bus\?\.Publish\(new RoomClearedSignal\s*\{\s*RoomId\s*=\s*string\.IsNullOrEmpty\(this\.roomId\)\s*\?\s*this\.roomType\.ToString\(\)\s*:\s*this\.roomId,\s*\}\);",
            RegexOptions.Multiline);

        if (!pattern.IsMatch(text))
        {
            return "FAIL: could not locate RoomClearedSignal publish block to patch.";
        }

        text = pattern.Replace(
            text,
            "this.Bus?.Publish(new RoomClearedSignal\n            {\n                RoomId = string.IsNullOrEmpty(this.roomId) ? this.roomType.ToString() : this.roomId,\n                SuppressGoldReward = this.roomType == RoomType.Shop || this.roomType == RoomType.Gap,\n            });",
            1);

        File.WriteAllText(RoomControllerPath, text);
        AssetDatabase.Refresh();
        return "Patched RoomController to SuppressGoldReward for Shop/Gap.";
    }
}
#endif
