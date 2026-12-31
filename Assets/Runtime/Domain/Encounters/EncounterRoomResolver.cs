using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Shared resolution for encounter directors that need the spatial room identity.
    /// Prefers parent hierarchy, then any identity in the same scene (additive module loads).
    /// </summary>
    public static class EncounterRoomResolver
    {
        public static IRoomIdentity Resolve(Component host)
        {
            if (host == null)
            {
                return null;
            }

            var fromParent = host.GetComponentInParent<IRoomIdentity>(true);
            if (fromParent != null)
            {
                return fromParent;
            }

            return FindInSameScene(host.gameObject.scene);
        }

        public static IRoomIdentity FindInSameScene(Scene scene)
        {
            if (!scene.IsValid())
            {
                return null;
            }

            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                var candidate = roots[i].GetComponent<IRoomIdentity>()
                    ?? roots[i].GetComponentInChildren<IRoomIdentity>(true);
                if (candidate != null)
                {
                    return candidate;
                }
            }

            return null;
        }
    }
}
