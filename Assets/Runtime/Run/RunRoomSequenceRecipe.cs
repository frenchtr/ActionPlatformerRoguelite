using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Designer-authored run length, room-type weights, and scene pools for random chain generation.
    /// </summary>
    [CreateAssetMenu(
        fileName = "RunRoomSequenceRecipe",
        menuName = "Action Platformer/Run/Room Sequence Recipe")]
    public sealed class RunRoomSequenceRecipe : ScriptableObject
    {
        [SerializeField]
        [Min(1)]
        private int midRoomCount = 30;

        [SerializeField]
        private RunRoomTypePool[] midRoomPools =
        {
            new RunRoomTypePool(RoomType.Horde, 60f, "TeachingHorde", "Horde_01", "Horde_02", "Horde_03"),
            new RunRoomTypePool(RoomType.Elite, 18f, "Elite"),
            new RunRoomTypePool(RoomType.Shop, 12f, "Shop"),
            new RunRoomTypePool(RoomType.Rest, 10f, "Rest"),
        };

        [Header("Fixed bookends")]
        [SerializeField]
        private string homeSceneName = "Hub";

        [SerializeField]
        private string gateSceneName = "Gate";

        [SerializeField]
        private string bossSceneName = "Boss";

        [Header("RNG")]
        [SerializeField]
        private bool useSeed;

        [SerializeField]
        private int seed;

        public int MidRoomCount => this.midRoomCount;

        public RunRoomTypePool[] MidRoomPools => this.midRoomPools;

        public string HomeSceneName => this.homeSceneName;

        public string GateSceneName => this.gateSceneName;

        public string BossSceneName => this.bossSceneName;

        public bool UseSeed => this.useSeed;

        public int Seed => this.seed;

        public void SetMidRoomCount(int count)
        {
            this.midRoomCount = Mathf.Max(1, count);
        }

        public void SetMidRoomPools(RunRoomTypePool[] pools)
        {
            this.midRoomPools = pools ?? System.Array.Empty<RunRoomTypePool>();
        }

        public void SetSeed(int value, bool enabled)
        {
            this.seed = value;
            this.useSeed = enabled;
        }

        public void SetBookendScenes(string home, string gate, string boss)
        {
            this.homeSceneName = string.IsNullOrEmpty(home) ? "Hub" : home;
            this.gateSceneName = string.IsNullOrEmpty(gate) ? "Gate" : gate;
            this.bossSceneName = string.IsNullOrEmpty(boss) ? "Boss" : boss;
        }
    }
}
