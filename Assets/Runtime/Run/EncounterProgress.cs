using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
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
    }
}
