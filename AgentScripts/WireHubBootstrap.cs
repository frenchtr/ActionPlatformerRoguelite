using UnityEngine;

/// <summary>
/// Legacy cleanup: Hub no longer boots Gameplay. Removes any leftover HubBootstrap objects.
/// Prefer entering Play from the Gameplay scene (GameplayBootstrap loads Hub additively).
/// </summary>
public static class WireHubBootstrap
{
    public static string Run()
    {
        var removed = 0;
        var transforms = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
        for (var i = 0; i < transforms.Length; i++)
        {
            var t = transforms[i];
            if (t == null || t.name != "HubBootstrap")
            {
                continue;
            }

            Object.DestroyImmediate(t.gameObject);
            removed++;
        }

        return removed == 0
            ? "No HubBootstrap objects found (Gameplay owns boot)."
            : $"Removed {removed} HubBootstrap GameObject(s). Enter Play from Gameplay.";
    }
}
