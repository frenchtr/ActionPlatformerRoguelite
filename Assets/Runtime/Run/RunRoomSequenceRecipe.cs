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
        [Tooltip("Added to enemy health per encounter room reached, once endless is active.")]
        private float enemyStatScalePerRoom = 0.04f;

        [SerializeField]
        [Min(0f)]
        [Tooltip("Added to enemy damage per encounter room reached, once endless is active.")]
        private float enemyDamageScalePerRoom = 0.015f;

        [SerializeField]
        [Min(0f)]
        [Tooltip("XP a cleared combat room is assumed to pay when judging whether the player is ahead. Unset assets (0) use 120.")]
        private float xpPerCombatRoom = PlayerLevelEnemyScale.DefaultXpPerCombatRoom;

        [SerializeField]
        [Min(0f)]
        [Tooltip("Enemy health and damage added per level the player is ahead of the combat rooms already cleared. Unset assets (0) use 0.08. Never reduces a room.")]
        private float scalePerSurplusLevel = PlayerLevelEnemyScale.DefaultScalePerSurplusLevel;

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
                "Combat_05",
                "Combat_06"),
            new RunRoomTypePool(RoomType.Elite, 10f, "Elite"),
            new RunRoomTypePool(RoomType.Shop, 14f, "Shop"),
            new RunRoomTypePool(RoomType.Rest, 24f, "Rest"),
            new RunRoomTypePool(RoomType.Event, 18f, "BoonSwap"),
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
        private SceneReference portalGateScene = new SceneReference("Gate");

        [SerializeField]
        [HideInInspector]
        private string portalGateSceneName;

        [SerializeField]
        private SceneReference crossroadsScene = new SceneReference("Crossroads");

        [SerializeField]
        [HideInInspector]
        private string crossroadsSceneName;

        [SerializeField]
        private SceneReference bossScene = new SceneReference("Boss");

        [SerializeField]
        [HideInInspector]
        private string bossSceneName;

        [Header("Crossroads spacing")]
        [SerializeField]
        [Min(1)]
        private int minPathStretch = 3;

        [SerializeField]
        [Min(1)]
        private int maxPathStretch = 5;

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
        /// Health added per encounter room reached during endless. Unset assets (0) use 0.04.
        /// </summary>
        public float EnemyStatScalePerRoom =>
            this.enemyStatScalePerRoom <= 0f ? 0.04f : this.enemyStatScalePerRoom;

        /// <summary>
        /// Damage added per encounter room reached during endless. Unset assets (0) use 0.015.
        /// </summary>
        public float EnemyDamageScalePerRoom =>
            this.enemyDamageScalePerRoom <= 0f ? 0.015f : this.enemyDamageScalePerRoom;

        /// <summary>
        /// XP a combat room is assumed to pay for the level-surplus check. Unset assets (0) use 120.
        /// </summary>
        public float XpPerCombatRoom =>
            this.xpPerCombatRoom <= 0f
                ? PlayerLevelEnemyScale.DefaultXpPerCombatRoom
                : this.xpPerCombatRoom;

        /// <summary>
        /// Health and damage added per level above the pace those rooms imply. Unset assets (0) use 0.08.
        /// </summary>
        public float ScalePerSurplusLevel =>
            this.scalePerSurplusLevel <= 0f
                ? PlayerLevelEnemyScale.DefaultScalePerSurplusLevel
                : this.scalePerSurplusLevel;

        public RunRoomTypePool[] MidRoomPools => this.midRoomPools;

        public string HomeSceneName => NameOf(this.homeScene, this.homeSceneName);

        public string GateSceneName => NameOf(this.gateScene, this.gateSceneName);

        public string PortalGateSceneName => NameOf(this.portalGateScene, this.portalGateSceneName);

        public string CrossroadsSceneName => NameOf(this.crossroadsScene, this.crossroadsSceneName);

        public string BossSceneName => NameOf(this.bossScene, this.bossSceneName);

        public int MinPathStretch => Mathf.Max(1, this.minPathStretch);

        public int MaxPathStretch => Mathf.Max(this.MinPathStretch, this.maxPathStretch);

        public bool UseSeed => this.useSeed;

        public int Seed => this.seed;

        public void SetMidRoomCount(int count)
        {
            this.midRoomCount = Mathf.Max(1, count);
        }

        public void SetEndlessTuning(int roomsBetweenBosses, float healthScalePerRoom, float damageScalePerRoom = 0.015f)
        {
            this.endlessRoomsBetweenBosses = Mathf.Max(1, roomsBetweenBosses);
            this.enemyStatScalePerRoom = Mathf.Max(0f, healthScalePerRoom);
            this.enemyDamageScalePerRoom = Mathf.Max(0f, damageScalePerRoom);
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
            this.SetBookendScenes(home, gate, boss, portalGate: null, crossroads: null);
        }

        public void SetBookendScenes(
            string home,
            string gate,
            string boss,
            string portalGate,
            string crossroads)
        {
            this.homeScene = new SceneReference(string.IsNullOrEmpty(home) ? "Hub" : home);
            this.gateScene = new SceneReference(string.IsNullOrEmpty(gate) ? "Gate" : gate);
            this.bossScene = new SceneReference(string.IsNullOrEmpty(boss) ? "Boss" : boss);
            var passage = string.IsNullOrEmpty(portalGate)
                ? (string.IsNullOrEmpty(gate) ? "Gate" : gate)
                : portalGate;
            this.portalGateScene = new SceneReference(passage);
            this.crossroadsScene = new SceneReference(
                string.IsNullOrEmpty(crossroads) ? "Crossroads" : crossroads);
            this.homeSceneName = string.Empty;
            this.gateSceneName = string.Empty;
            this.bossSceneName = string.Empty;
            this.portalGateSceneName = string.Empty;
            this.crossroadsSceneName = string.Empty;
        }

        public void SetPathStretch(int minInclusive, int maxInclusive)
        {
            this.minPathStretch = Mathf.Max(1, minInclusive);
            this.maxPathStretch = Mathf.Max(this.minPathStretch, maxInclusive);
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
            this.portalGateScene = MigrateBookend(this.portalGateScene, ref this.portalGateSceneName);
            this.crossroadsScene = MigrateBookend(this.crossroadsScene, ref this.crossroadsSceneName);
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
