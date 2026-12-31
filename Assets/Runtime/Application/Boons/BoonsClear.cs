using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Boons
{
    /// <summary>
    /// Boons clear for a new Run. Reads the player body; does not query IRunHost.
    /// </summary>
    public sealed class BoonsClear : IBoons
    {
        private readonly ScriptablePlayerService playerService;

        public BoonsClear(ScriptablePlayerService playerService = null)
        {
            this.playerService = playerService;
        }

        public void ResetForNewRun()
        {
            var root = this.ResolvePlayerRoot();
            this.ClearBuild(BoonBuildParts.FromPlayer(root));
        }

        public void ClearBuild(BoonBuildParts parts)
        {
            BoonBuild.ResetForNewRun(parts);
        }

        private GameObject ResolvePlayerRoot()
        {
            var bound = this.playerService?.Player?.Root;
            if (bound != null)
            {
                return bound.gameObject;
            }

            var player = Object.FindAnyObjectByType<PlayerCharacter>(FindObjectsInactive.Include);
            return player != null ? player.gameObject : null;
        }
    }
}
