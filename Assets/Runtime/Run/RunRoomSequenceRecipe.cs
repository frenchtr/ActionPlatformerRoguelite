using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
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
    public sealed class RunRoomSequenceRecipe : ScriptableObject, ISerializationCallbackReceiver
    {
        [SerializeField]
        [Min(1)]
        private int midRoomCount = 30;

        [SerializeField]
        [Min(1)]
        [Tooltip("Encounter rooms between bosses after the player continues into endless mode.")]
        private int endlessRoomsBetweenBosses = 20;

        [SerializeField]
        [Min(0f)]
        [Tooltip("Added to enemy health and damage per encounter room reached, once endless is active.")]
        private float enemyStatScalePerRoom = 0.04f;

        [SerializeField]
        private RunRoomTypePool[] midRoomPools =
        {
            // TeachingHorde stays in the pool for now but EncounterChainBuilder only allows it as mid[0].
            // Later: drop it from the recipe and let a director inject it on first runs.
            new RunRoomTypePool(
                RoomType.Horde,
                52f,
                "TeachingHorde",
                "Combat_01",
                "Combat_02",
                "Combat_03",
                "Combat_04",
                "Combat_05"),
            new RunRoomTypePool(RoomType.Elite, 10f, "Elite"),
            new RunRoomTypePool(RoomType.Shop, 14f, "Shop"),
            new RunRoomTypePool(RoomType.Rest, 24f, "Rest"),
            new RunRoomTypePool(RoomType.Event, 12f, "Event"),
        };

        [Header("Fixed bookends")]
        [SerializeField]
        private SceneReference homeScene = new SceneReference("Hub");

        [SerializeField]
        [HideInInspector]
        private string homeSceneName;

        [SerializeField]
        private SceneReference gateScene = new SceneReference("Gate");

        [SerializeField]
        [HideInInspector]
        private string gateSceneName;

        [SerializeField]
        private SceneReference bossScene = new SceneReference("Boss");

        [SerializeField]
        [HideInInspector]
        private string bossSceneName;

        [Header("RNG")]
        [SerializeField]
        private bool useSeed;

        [SerializeField]
        private int seed;

        public int MidRoomCount => this.midRoomCount;

        /// <summary>
        /// Encounter rooms per endless segment. Unset assets (0) use 20.
        /// </summary>
        public int EndlessRoomsBetweenBosses =>
            this.endlessRoomsBetweenBosses < 1 ? 20 : this.endlessRoomsBetweenBosses;

        /// <summary>
        /// Health and damage added per encounter room reached during endless. Unset assets (0) use 0.04.
        /// </summary>
        public float EnemyStatScalePerRoom =>
            this.enemyStatScalePerRoom <= 0f ? 0.04f : this.enemyStatScalePerRoom;

        public RunRoomTypePool[] MidRoomPools => this.midRoomPools;

        public string HomeSceneName => NameOf(this.homeScene, this.homeSceneName);

        public string GateSceneName => NameOf(this.gateScene, this.gateSceneName);

        public string BossSceneName => NameOf(this.bossScene, this.bossSceneName);

        public bool UseSeed => this.useSeed;

        public int Seed => this.seed;

        public void SetMidRoomCount(int count)
        {
            this.midRoomCount = Mathf.Max(1, count);
        }

        public void SetEndlessTuning(int roomsBetweenBosses, float statScalePerRoom)
        {
            this.endlessRoomsBetweenBosses = Mathf.Max(1, roomsBetweenBosses);
            this.enemyStatScalePerRoom = Mathf.Max(0f, statScalePerRoom);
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
            this.homeScene = new SceneReference(string.IsNullOrEmpty(home) ? "Hub" : home);
            this.gateScene = new SceneReference(string.IsNullOrEmpty(gate) ? "Gate" : gate);
            this.bossScene = new SceneReference(string.IsNullOrEmpty(boss) ? "Boss" : boss);
            this.homeSceneName = string.Empty;
            this.gateSceneName = string.Empty;
            this.bossSceneName = string.Empty;
        }

        public void OnBeforeSerialize()
        {
            this.MigrateScenes();
        }

        public void OnAfterDeserialize()
        {
            this.MigrateScenes();
        }

        private void MigrateScenes()
        {
            this.homeScene = MigrateBookend(this.homeScene, ref this.homeSceneName);
            this.gateScene = MigrateBookend(this.gateScene, ref this.gateSceneName);
            this.bossScene = MigrateBookend(this.bossScene, ref this.bossSceneName);

            if (this.midRoomPools == null)
            {
                return;
            }

            for (var i = 0; i < this.midRoomPools.Length; i++)
            {
                this.midRoomPools[i] = this.midRoomPools[i].Migrated();
            }
        }

        private static SceneReference MigrateBookend(SceneReference scene, ref string legacyName)
        {
            if (!scene.IsAssigned && !string.IsNullOrEmpty(legacyName))
            {
                scene = new SceneReference(legacyName);
            }

            if (scene.IsAssigned)
            {
                legacyName = string.Empty;
            }

            return scene;
        }

        private static string NameOf(SceneReference scene, string legacyName)
        {
            return scene.IsAssigned ? scene.SceneName : (legacyName ?? string.Empty);
        }
    }
}
