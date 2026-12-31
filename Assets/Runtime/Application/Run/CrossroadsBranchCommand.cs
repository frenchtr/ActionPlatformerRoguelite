using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Run
{
    /// <summary>
    /// Crossroads branch command. Rewrites the Sequence slot for the chosen path
    /// without exposing the streamer or navigator.
    /// </summary>
    public static class CrossroadsBranchCommand
    {
        public static bool ChooseBranch(
            EncounterChainDefinition definition,
            int nextCombatIndex,
            string sceneName,
            RoomType roomType)
        {
            if (definition == null || string.IsNullOrEmpty(sceneName))
            {
                return false;
            }

            return definition.TrySetEntry(
                nextCombatIndex,
                new EncounterChainEntry(sceneName, roomType));
        }
    }
}
