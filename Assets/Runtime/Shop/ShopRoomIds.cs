using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop
{
    /// <summary>
    /// Stable ledger keys for shop rooms that share the Shop scene.
    /// Each chain index keeps its own stock, including sold flags, for the run.
    /// </summary>
    public static class ShopRoomIds
    {
        public static string ForChainIndex(int chainIndex)
        {
            return $"Shop_{chainIndex}";
        }

        public static void Assign(Rooms.Room room, int chainIndex)
        {
            if (room == null || room.RoomType != RoomType.Shop)
            {
                return;
            }

            room.Configure(RoomType.Shop, ForChainIndex(chainIndex));
        }
    }
}
