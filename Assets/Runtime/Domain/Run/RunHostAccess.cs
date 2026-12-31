using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Run
{
    /// <summary>
    /// Resolves the run host from the player body. IPlayer does not expose RunHost.
    /// </summary>
    public static class RunHostAccess
    {
        public static RunHostBehaviour FromPlayer(IPlayer player)
        {
            var root = player != null ? player.Root : null;
            if (root == null)
            {
                return Object.FindFirstObjectByType<RunHostBehaviour>();
            }

            return root.GetComponent<RunHostBehaviour>()
                ?? root.GetComponentInChildren<RunHostBehaviour>(true)
                ?? Object.FindFirstObjectByType<RunHostBehaviour>();
        }

        public static IRunHost HostFromPlayer(IPlayer player)
        {
            return FromPlayer(player);
        }
    }
}
