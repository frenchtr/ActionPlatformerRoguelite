using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Health
{
    /// <summary>
    /// Resolves player Vitals from the body. Other modules do not read Health off IPlayer.
    /// </summary>
    public static class VitalsAccess
    {
        public static HealthBehaviour PlayerHealth(IPlayer player)
        {
            return Find<HealthBehaviour>(player);
        }

        public static HealthBehaviour PlayerHealth(IPlayerService playerService)
        {
            return PlayerHealth(playerService != null ? playerService.Player : null);
        }

        public static HealthBehaviour PlayerHealth(ScriptablePlayerService playerService)
        {
            return PlayerHealth((IPlayerService)playerService);
        }

        public static T Find<T>(IPlayer player) where T : Component
        {
            var root = player != null ? player.Root : null;
            if (root == null)
            {
                return null;
            }

            return root.GetComponent<T>() ?? root.GetComponentInChildren<T>(true);
        }
    }
}
