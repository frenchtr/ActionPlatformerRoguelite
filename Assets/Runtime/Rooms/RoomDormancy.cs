using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Wakes <see cref="IDormantEncounter"/> content under a loaded module once the player
    /// is close enough (preceding Gate throat).
    /// </summary>
    public static class RoomDormancy
    {
        public static void WakeEncounters(Component root)
        {
            if (root == null)
            {
                return;
            }

            var encounters = root.GetComponentsInChildren<IDormantEncounter>(true);
            for (var i = 0; i < encounters.Length; i++)
            {
                var encounter = encounters[i];
                if (encounter != null && encounter.IsDormant)
                {
                    encounter.Wake();
                }
            }
        }

        public static void WakeEncounters(GameObject root)
        {
            if (root == null)
            {
                return;
            }

            WakeEncounters(root.transform);
        }
    }
}
