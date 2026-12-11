using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.DebugConsole
{
    public enum RoomForceClearPath
    {
        Skip = 0,
        Event = 1,
        Horde = 2,
        Elite = 3,
        Boss = 4,
        Signal = 5,
    }

    /// <summary>
    /// Picks how a dev clear finishes a room. Unsealed rooms are left alone.
    /// An event NPC wins over a combat director. A bare signal is the fallback.
    /// </summary>
    public static class RoomForceClearPlan
    {
        public static RoomForceClearPath Choose(
            bool roomFound,
            RoomType roomType,
            bool hasEventNpc,
            bool hasWaveDirector,
            bool hasEliteDirector,
            bool hasBossActivator)
        {
            if (roomFound && !RoomExitClearPolicy.RequiresClear(roomType))
            {
                return RoomForceClearPath.Skip;
            }

            if (hasEventNpc)
            {
                return RoomForceClearPath.Event;
            }

            if (hasWaveDirector)
            {
                return RoomForceClearPath.Horde;
            }

            if (hasEliteDirector)
            {
                return RoomForceClearPath.Elite;
            }

            if (hasBossActivator)
            {
                return RoomForceClearPath.Boss;
            }

            return RoomForceClearPath.Signal;
        }
    }
}
