using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Decides which room types keep their exit sealed until the room is cleared.
    /// </summary>
    public static class RoomExitClearPolicy
    {
        public static bool RequiresClear(RoomType roomType)
        {
            switch (roomType)
            {
                case RoomType.Horde:
                case RoomType.Elite:
                case RoomType.Boss:
                case RoomType.Event:
                    return true;
                default:
                    return false;
            }
        }
    }
}
