using UnityEngine;
using UnityEngine.SceneManagement;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Shared resolution for encounter directors that need the spatial <see cref="RoomModule"/> shell.
    /// Prefers parent hierarchy, then any Room in the same scene (additive module loads).
    /// </summary>
    public static class EncounterRoomResolver
    {
        public static RoomModule Resolve(Component host)
        {
            if (host == null)
            {
                return null;
            }

            var fromParent = host.GetComponentInParent<RoomModule>(true);
            if (fromParent != null)
            {
                return fromParent;
            }

            return FindInSameScene(host.gameObject.scene);
        }

        public static RoomModule FindInSameScene(Scene scene)
        {
            if (!scene.IsValid())
            {
                return null;
            }

            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                var candidate = roots[i].GetComponent<RoomModule>()
                    ?? roots[i].GetComponentInChildren<RoomModule>(true);
                if (candidate != null)
                {
                    return candidate;
                }
            }

            return null;
        }
    }
}
