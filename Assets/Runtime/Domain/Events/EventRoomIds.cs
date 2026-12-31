using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Events
{
    /// <summary>
    /// Stable room ids for event rooms that share the Event scene.
    /// A clear must unlock only the visit that published it.
    /// </summary>
    public static class EventRoomIds
    {
        public static string ForChainIndex(int chainIndex)
        {
            return $"Event_{chainIndex}";
        }

        public static void Assign(RoomModule room, int chainIndex)
        {
            if (room == null || room.RoomType != RoomType.Event)
            {
                return;
            }

            room.Configure(RoomType.Event, ForChainIndex(chainIndex));
        }
    }
}
