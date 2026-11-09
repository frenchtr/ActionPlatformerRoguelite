using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.ClearCriteria
{
    public static class RoomClearCriteriaFactory
    {
        public static IRoomClearCriteria Create(RoomType roomType)
        {
            return roomType switch
            {
                RoomType.Shop => new AutoClearCriteria(),
                RoomType.Gap => new AutoClearCriteria(),
                RoomType.Event => new EventClearCriteria(),
                RoomType.Horde => new KillTargetsClearCriteria(),
                RoomType.Elite => new KillTargetsClearCriteria(),
                RoomType.Boss => new KillTargetsClearCriteria(),
                _ => throw new ArgumentOutOfRangeException(nameof(roomType), roomType, null),
            };
        }

        public static bool HasForwardExit(RoomType roomType)
        {
            // Every room class including Boss walks forward into the next module (Hub after Boss).
            _ = roomType;
            return true;
        }
    }
}
