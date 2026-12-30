using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Run
{
    /// <summary>
    /// How far the current run has gone, counted in encounter rooms (not gates or hubs).
    /// </summary>
    public static class EncounterProgress
    {
        public static int CountEncounterRoomsReached(EncounterChain chain, int currentChainIndex)
        {
            if (chain == null || chain.Count == 0 || currentChainIndex < 0)
            {
                return 0;
            }

            var last = Mathf.Min(currentChainIndex, chain.Count - 1);
            var count = 0;
            for (var i = 0; i <= last; i++)
            {
                var type = chain.GetRoomType(i);
                if (type is RoomType.Home or RoomType.Gate)
                {
                    continue;
                }

                count++;
            }

            return count;
        }

        /// <summary>
        /// Horde, elite, and boss rooms strictly before <paramref name="currentChainIndex"/>.
        /// The current room has not paid its XP yet.
        /// </summary>
        public static int CountCombatRoomsBefore(EncounterChain chain, int currentChainIndex)
        {
            if (chain == null || chain.Count == 0 || currentChainIndex <= 0)
            {
                return 0;
            }

            var lastExclusive = Mathf.Min(currentChainIndex, chain.Count);
            var count = 0;
            for (var i = 0; i < lastExclusive; i++)
            {
                var type = chain.GetRoomType(i);
                if (type is RoomType.Horde or RoomType.Elite or RoomType.Boss)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
