#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MeleeDefense;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using Unity.Behavior;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.AI
{
    /// <summary>
    /// Rewires the MeleeEnemy, Elite, and Boss prefabs onto the modular
    /// KCC + Sensor + AI Behaviour + Unity.Behavior Graph architecture.
    /// </summary>
    public static class AIPrefabWirer
    {
        private const string MeleeEnemyPrefabPath = "Assets/Runtime/Enemy/MeleeEnemy.prefab";
        private const string FlankerEnemyPrefabPath = "Assets/Runtime/Enemy/FlankerEnemy.prefab";
        private const string RangedEnemyPrefabPath = "Assets/Runtime/Enemy/RangedEnemy.prefab";
        private const string ElitePrefabPath = "Assets/Runtime/Elite/Elite.prefab";
        private const string BossPrefabPath = "Assets/Runtime/Boss/Boss.prefab";
        private const string SpawnTablePath = "Assets/Runtime/Room/SpawnTable.asset";
        private const string FormationFlankPath = "Assets/Runtime/Room/Formations/Formation_Flank.asset";
        private const string FormationMeleePath = "Assets/Runtime/Room/Formations/Formation_Melee.asset";
        private const string RangedMixFormationPath = "Assets/Runtime/Room/Formations/Formation_RangedMix.asset";
        private const string Combat02ScenePath = "Assets/Scenes/Gameplay/Rooms/Combat_02.unity";
        private const string MeleeFormationGuid = "f6a7b8c9d0e14f2a3b4c5d6e7f8091a2";
        private const string BowPrefabPath = "Assets/Runtime/Weapon/Bow.prefab";

        // Combat_02 is owned by Formation_RangedMix; keep flank on the other horde rooms.
        private static readonly string[] FlankCombatRoomPaths =
        {
            "Assets/Scenes/Gameplay/Rooms/Combat_01.unity",
            "Assets/Scenes/Gameplay/Rooms/Combat_03.unity",
            "Assets/Scenes/Gameplay/Rooms/Combat_04.unity",
            "Assets/Scenes/Gameplay/Rooms/Combat_05.unity",
        };

        private static readonly string[] FlankWaveHostPrefabPaths =
        {
            "Assets/Runtime/Arena/FirstArenaLevel.prefab",
            "Assets/Scenes/SyntyKitbash/EnchantedForestTraining.prefab",
            "Assets/Runtime/Environments/TeachingHorde.prefab",
            "Assets/Runtime/Environments/Combat_06.prefab",
        };

        private const string SignalBusGuid = "c96a6d90602823a428fda4f52769b95d";
        private const string PlayerServiceGuid = "e7cb5cf3ed594ba493f313afe823280d";
        private const string TelegraphMatGuid = "8056c96a3cf250f45ab5a49ffc9d1389";

        private static readonly HashSet<string> LegacyComponentTypeNames = new(StringComparer.Ordinal)
        {
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy.EnemyPatrolBrain",
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy.EnemySlashAttack",
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy.EnemyContactDamage",
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.ContactDamageBehaviour",
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss.BossController",
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss.BossSensor",
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss.BossTelegraph",
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss.BossHitFlash",
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss.BossContactDamage",
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss.BossAttackFeedback",
            "TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AIVerbRegistry",
        };

        [MenuItem("Tools/AI/Wire All AI Prefabs")]
        public static void WireAllMenu()
        {
            WireAll();
        }

        public static void WireAllFromBatch()
        {
            AIGraphBuilder.BuildAllFromBatch();
            WireAll();
            WireFlankerContentFromBatch();
        }

        public static void WireFlankerContentFromBatch()
        {
            var signalBus = LoadAssetByGuid<ScriptableSignalBus>(SignalBusGuid);
            var playerService = LoadAssetByGuid<ScriptablePlayerService>(PlayerServiceGuid);
            var telegraphMat = LoadAssetByGuid<Material>(TelegraphMatGuid);
            WireFlankerEnemy(signalBus, playerService, telegraphMat);
            WireFlankerSpawnContent();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[AIPrefabWirer] Successfully wired FlankerEnemy content.");
        }

        public static void WireAll()
        {
            var signalBus = LoadAssetByGuid<ScriptableSignalBus>(SignalBusGuid);
            var playerService = LoadAssetByGuid<ScriptablePlayerService>(PlayerServiceGuid);
            var telegraphMat = LoadAssetByGuid<Material>(TelegraphMatGuid);

            WireMeleeEnemy(signalBus, playerService, telegraphMat);
            WireFlankerEnemy(signalBus, playerService, telegraphMat);
            WireElite(signalBus, playerService, telegraphMat);
            WireBoss(signalBus, playerService, telegraphMat);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[AIPrefabWirer] Successfully rewired MeleeEnemy, FlankerEnemy, Elite, and Boss prefabs.");
        }

        public static void WireRangedEnemyFromBatch()
        {
            AIGraphBuilder.BuildRangedChaffFromBatch();

            var signalBus = LoadAssetByGuid<ScriptableSignalBus>(SignalBusGuid);
            var playerService = LoadAssetByGuid<ScriptablePlayerService>(PlayerServiceGuid);
            var telegraphMat = LoadAssetByGuid<Material>(TelegraphMatGuid);
            WireRangedEnemy(signalBus, playerService, telegraphMat);

            var rangedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RangedEnemyPrefabPath);
            var meleePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MeleeEnemyPrefabPath);
            if (rangedPrefab == null || meleePrefab == null)
            {
                throw new InvalidOperationException("Ranged or melee prefab failed to load after wiring.");
            }

            EnsureSpawnCost(rangedPrefab, 1);
            var formation = EnsureRangedMix(rangedPrefab, meleePrefab);
            PointCombat02At(formation);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[AIPrefabWirer] Wired RangedEnemy, Formation_RangedMix, and Combat_02.");
        }

        private static void WireRangedEnemy(
            ScriptableSignalBus signalBus,
            ScriptablePlayerService playerService,
            Material telegraphMat)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(RangedEnemyPrefabPath) == null)
            {
                if (!AssetDatabase.CopyAsset(MeleeEnemyPrefabPath, RangedEnemyPrefabPath))
                {
                    throw new InvalidOperationException($"Failed to copy {MeleeEnemyPrefabPath} to {RangedEnemyPrefabPath}.");
                }
            }

            var root = PrefabUtility.LoadPrefabContents(RangedEnemyPrefabPath);
            try
            {
                root.name = "RangedEnemy";
                var slash = root.GetComponent<MeleeSlashBehaviour>();
                if (slash != null)
                {
                    UnityEngine.Object.DestroyImmediate(slash);
                }

                var gfx = root.transform.Find("GFX");
                var bodyRenderer = ActiveBodyRenderer(gfx);
                var slashVisual = root.transform.Find("SlashVisual");
                var slashRenderer = slashVisual != null ? slashVisual.GetComponent<Renderer>() : null;
                var telegraphVisual = EnsureTelegraphVisualChild(root.transform, telegraphMat);
                var telegraphRenderer = telegraphVisual.GetComponent<Renderer>();

                var movement = GetOrAdd<CharacterMovementController>(root);
                var motor = root.GetComponent("KinematicCharacterMotor");
                var moveModule = GetOrAdd<MoveModule>(root);
                var jumpModule = GetOrAdd<JumpModule>(root);
                var bridge = GetOrAdd<AICommandBridge>(root);
                var motionModule = GetOrAdd<AIMotionModule>(root);
                GetOrAdd<StuckSensor>(root);

                ConfigureMoveModule(moveModule, maxSpeed: 3.5f, sharpness: 15f, airAccel: 40f);
                ConfigureEnemyJump(jumpModule);
                ConfigureMovementController(movement, motor, bridge, gfx, ignoreOtherMotors: true, moveModule, motionModule, jumpModule);
                ConfigureBridgeAndMotion(bridge, motionModule, movement, moveModule, motor);

                var health = GetOrAdd<HealthBehaviour>(root);
                GetOrAdd<RiposteVulnerabilityBehaviour>(root);
                var killable = GetOrAdd<KillableBehaviour>(root);
                SetSerializedBool(killable, "destroyOnKill", false);

                var enemyDeath = GetOrAdd<EnemyDeath>(root);
                ConfigureEnemyDeath(enemyDeath, health, signalBus);

                var agent = GetOrAdd<BehaviorGraphAgent>(root);
                var targetSensor = GetOrAdd<PlayerTargetSensor>(root);
                var arenaSensor = GetOrAdd<ArenaBoundsSensor>(root);
                var phaseProfile = GetOrAdd<CombatPhaseProfile>(root);
                var phaseSensor = GetOrAdd<CombatPhaseSensor>(root);
                var squadSensor = GetOrAdd<SquadMemberSensor>(root);
                var instanceConfig = GetOrAdd<AIEntityInstanceConfig>(root);

                ConfigureSensors(agent, targetSensor, arenaSensor, phaseSensor, squadSensor, phaseProfile,
                    movement, health, playerService, arenaFallbackHalfWidth: 10f, arenaEdgeMargin: 1.0f);
                phaseProfile.Configure(0.8f, CombatPhaseProfile.CreateFlatDefaults());
                EditorUtility.SetDirty(phaseProfile);

                var telegraph = GetOrAdd<AttackTelegraphVisual>(root);
                ConfigureTelegraphVisual(telegraph, telegraphVisual, telegraphRenderer);

                var feedback = GetOrAdd<AttackActiveFeedback>(root);
                ConfigureActiveFeedback(feedback, slashVisual, slashRenderer, bodyRenderer);

                var hitFlash = GetOrAdd<DamageHitFlash>(root);
                ConfigureHitFlash(hitFlash, health, signalBus);

                var patrol = GetOrAdd<PatrolBehaviour>(root);
                SetSerializedEnum(patrol, "facingPolicy", (int)VerbFacingPolicy.None);
                SetSerializedObjectRef(patrol, "commandBridge", bridge);
                SetSerializedObjectRef(patrol, "motionModule", motionModule);
                SetSerializedFloat(patrol, "patrolHalfWidth", 2f);
                SetSerializedInt(patrol, "initialFacingSign", 1);
                SetSerializedBool(patrol, "reverseOnWallHit", true);

                var chase = GetOrAdd<ChaseBehaviour>(root);
                SetSerializedObjectRef(chase, "commandBridge", bridge);
                SetSerializedObjectRef(chase, "targetSensor", targetSensor);
                SetSerializedFloat(chase, "defaultStoppingDistance", 0.75f);

                var shot = GetOrAdd<RangedShotBehaviour>(root);
                ConfigureCombatBase(shot, bridge, motionModule, targetSensor, arenaSensor, phaseProfile, telegraph, feedback, health);
                SetSerializedBool(shot, "isParryable", true);
                SetSerializedFloat(shot, "telegraphDuration", 0.4f);
                SetSerializedFloat(shot, "activeDuration", 0.15f);
                SetSerializedFloat(shot, "recoveryDuration", 0.7f);
                SetSerializedFloat(shot, "charge", 1f);
                SetSerializedVector3(shot, "laneSize", new Vector3(16f, 0.35f, 0.5f));
                SetSerializedVector3(shot, "laneOffset", new Vector3(8.4f, 1f, 0f));
                SetSerializedObjectRef(shot, "bowPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(BowPrefabPath));

                if (gfx != null)
                {
                    RemovePlaceholderBow(gfx);
                }

                var shellGraph = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(AIGraphBuilder.EntityShellGraphPath);
                var brain = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(AIGraphBuilder.RangedChaffArchetypePath);
                if (shellGraph == null || brain == null)
                {
                    throw new InvalidOperationException("Ranged chaff graph or entity shell failed to load.");
                }

                var idle = root.GetComponent<PatrolBehaviour>();
                ConfigureInstanceAndAgent(
                    instanceConfig,
                    agent,
                    root,
                    shellGraph,
                    brainGraph: brain,
                    phaseTransitionVerb: null,
                    idleVerb: idle,
                    aggroRange: 16f,
                    meleeRange: 4.5f,
                    longRange: 12f,
                    lowHealthThreshold: 0.25f,
                    restDuration: 0.8f);

                PrefabUtility.SaveAsPrefabAsset(root, RangedEnemyPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void RemovePlaceholderBow(Transform gfx)
        {
            var placeholder = gfx.Find("Bow");
            if (placeholder == null || placeholder.GetComponentInChildren<BowLooseEffect>(true) != null)
            {
                return;
            }

            UnityEngine.Object.DestroyImmediate(placeholder.gameObject);
        }

        private static void EnsureSpawnCost(GameObject prefab, int cost)
        {
            var table = AssetDatabase.LoadAssetAtPath<SpawnTable>(SpawnTablePath);
            if (table == null)
            {
                throw new InvalidOperationException($"Missing spawn table at {SpawnTablePath}.");
            }

            var serialized = new SerializedObject(table);
            var entries = serialized.FindProperty("entries");
            for (var i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("Prefab").objectReferenceValue == prefab)
                {
                    entry.FindPropertyRelative("Cost").intValue = cost;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(table);
                    return;
                }
            }

            var index = entries.arraySize;
            entries.arraySize = index + 1;
            var added = entries.GetArrayElementAtIndex(index);
            added.FindPropertyRelative("Prefab").objectReferenceValue = prefab;
            added.FindPropertyRelative("Cost").intValue = cost;
            added.FindPropertyRelative("Priority").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(table);
        }

        private static Formation EnsureRangedMix(GameObject rangedPrefab, GameObject meleePrefab)
        {
            var formation = AssetDatabase.LoadAssetAtPath<Formation>(RangedMixFormationPath);
            if (formation == null)
            {
                formation = ScriptableObject.CreateInstance<Formation>();
                AssetDatabase.CreateAsset(formation, RangedMixFormationPath);
            }

            formation.name = "Formation_RangedMix";
            var serialized = new SerializedObject(formation);
            var members = serialized.FindProperty("members");
            members.arraySize = 2;
            WriteMember(members.GetArrayElementAtIndex(0), rangedPrefab, required: false, ratio: 1);
            WriteMember(members.GetArrayElementAtIndex(1), meleePrefab, required: false, ratio: 2);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(formation);
            return formation;
        }

        private static void WriteMember(SerializedProperty member, GameObject prefab, bool required, int ratio)
        {
            member.FindPropertyRelative("Prefab").objectReferenceValue = prefab;
            member.FindPropertyRelative("Required").boolValue = required;
            member.FindPropertyRelative("Ratio").intValue = ratio;
        }

        private static void PointCombat02At(Formation formation)
        {
            EditorSceneManager.OpenScene(Combat02ScenePath, OpenSceneMode.Single);
            var director = UnityEngine.Object.FindAnyObjectByType<RoomWaveDirector>();
            if (director == null)
            {
                throw new InvalidOperationException($"No RoomWaveDirector in {Combat02ScenePath}.");
            }

            var ranged = AssetDatabase.LoadAssetAtPath<Formation>(RangedMixFormationPath);
            var flank = AssetDatabase.LoadAssetAtPath<Formation>(FormationFlankPath);
            var melee = AssetDatabase.LoadAssetAtPath<Formation>(FormationMeleePath);
            if (ranged == null || melee == null)
            {
                throw new InvalidOperationException("Missing ranged or melee formation while fielding Combat_02.");
            }

            var so = new SerializedObject(director);
            var formations = so.FindProperty("formations");
            formations.ClearArray();
            formations.InsertArrayElementAtIndex(0);
            formations.GetArrayElementAtIndex(0).objectReferenceValue = ranged;
            if (flank != null)
            {
                formations.InsertArrayElementAtIndex(1);
                formations.GetArrayElementAtIndex(1).objectReferenceValue = flank;
                formations.InsertArrayElementAtIndex(2);
                formations.GetArrayElementAtIndex(2).objectReferenceValue = melee;
            }
            else
            {
                formations.InsertArrayElementAtIndex(1);
                formations.GetArrayElementAtIndex(1).objectReferenceValue = melee;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(director);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }

        private static void WireMeleeEnemy(
            ScriptableSignalBus signalBus,
            ScriptablePlayerService playerService,
            Material telegraphMat)
        {
            var root = PrefabUtility.LoadPrefabContents(MeleeEnemyPrefabPath);
            try
            {
                RemoveLegacyComponents(root);

                var gfx = root.transform.Find("GFX");
                var bodyRenderer = ActiveBodyRenderer(gfx);
                var slashVisual = root.transform.Find("SlashVisual");
                var slashRenderer = slashVisual != null ? slashVisual.GetComponent<Renderer>() : null;
                var telegraphVisual = EnsureTelegraphVisualChild(root.transform, telegraphMat);
                var telegraphRenderer = telegraphVisual.GetComponent<Renderer>();

                var movement = GetOrAdd<CharacterMovementController>(root);
                var motor = root.GetComponent("KinematicCharacterMotor");
                var moveModule = GetOrAdd<MoveModule>(root);
                var jumpModule = GetOrAdd<JumpModule>(root);
                var bridge = GetOrAdd<AICommandBridge>(root);
                var motionModule = GetOrAdd<AIMotionModule>(root);
                GetOrAdd<StuckSensor>(root);

                ConfigureMoveModule(moveModule, maxSpeed: 3.5f, sharpness: 15f, airAccel: 40f);
                ConfigureEnemyJump(jumpModule);
                ConfigureMovementController(movement, motor, bridge, gfx, ignoreOtherMotors: true, moveModule, motionModule, jumpModule);
                ConfigureBridgeAndMotion(bridge, motionModule, movement, moveModule, motor);

                var health = GetOrAdd<HealthBehaviour>(root);
                GetOrAdd<RiposteVulnerabilityBehaviour>(root);
                var killable = GetOrAdd<KillableBehaviour>(root);
                SetSerializedBool(killable, "destroyOnKill", false);

                var enemyDeath = GetOrAdd<EnemyDeath>(root);
                ConfigureEnemyDeath(enemyDeath, health, signalBus);

                var agent = GetOrAdd<BehaviorGraphAgent>(root);
                var targetSensor = GetOrAdd<PlayerTargetSensor>(root);
                var arenaSensor = GetOrAdd<ArenaBoundsSensor>(root);
                var phaseProfile = GetOrAdd<CombatPhaseProfile>(root);
                var phaseSensor = GetOrAdd<CombatPhaseSensor>(root);
                var squadSensor = GetOrAdd<SquadMemberSensor>(root);
                var instanceConfig = GetOrAdd<AIEntityInstanceConfig>(root);

                ConfigureSensors(agent, targetSensor, arenaSensor, phaseSensor, squadSensor, phaseProfile,
                    movement, health, playerService, arenaFallbackHalfWidth: 10f, arenaEdgeMargin: 1.0f);
                phaseProfile.Configure(0.8f, CombatPhaseProfile.CreateFlatDefaults());
                EditorUtility.SetDirty(phaseProfile);

                var telegraph = GetOrAdd<AttackTelegraphVisual>(root);
                ConfigureTelegraphVisual(telegraph, telegraphVisual, telegraphRenderer);

                var feedback = GetOrAdd<AttackActiveFeedback>(root);
                ConfigureActiveFeedback(feedback, slashVisual, slashRenderer, bodyRenderer);

                var hitFlash = GetOrAdd<DamageHitFlash>(root);
                ConfigureHitFlash(hitFlash, health, signalBus);

                var patrol = GetOrAdd<PatrolBehaviour>(root);
                SetSerializedEnum(patrol, "facingPolicy", (int)VerbFacingPolicy.None);
                SetSerializedObjectRef(patrol, "commandBridge", bridge);
                SetSerializedObjectRef(patrol, "motionModule", motionModule);
                SetSerializedFloat(patrol, "patrolHalfWidth", 2f);
                SetSerializedInt(patrol, "initialFacingSign", 1);
                SetSerializedBool(patrol, "reverseOnWallHit", true);

                var chase = GetOrAdd<ChaseBehaviour>(root);
                SetSerializedObjectRef(chase, "commandBridge", bridge);
                SetSerializedObjectRef(chase, "targetSensor", targetSensor);
                SetSerializedFloat(chase, "defaultStoppingDistance", 1.5f);

                var slash = GetOrAdd<MeleeSlashBehaviour>(root);
                ConfigureCombatBase(slash, bridge, motionModule, targetSensor, arenaSensor, phaseProfile, telegraph, feedback, health);
                SetSerializedBool(slash, "isParryable", true);
                SetSerializedFloat(slash, "telegraphDuration", 0.25f);
                SetSerializedFloat(slash, "activeDuration", 0.25f);
                SetSerializedFloat(slash, "recoveryDuration", 0.35f);
                SetSerializedFloat(slash, "damage", 12f);
                SetSerializedVector3(slash, "hitboxSize", new Vector3(1.1f, 1.1f, 1f));
                SetSerializedVector3(slash, "hitboxOffset", new Vector3(0.75f, 0.7f, 0f));
                SetSerializedFloat(slash, "lungeDistance", 0f);
                SetSerializedBool(slash, "lungeOnFirstSwipe", false);
                SetSerializedInt(slash, "baseSwipeCount", 1);
                SetSerializedBool(slash, "usePhaseSwipeCount", false);

                var shellGraph = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(AIGraphBuilder.EntityShellGraphPath);
                var aggressiveBrain = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(AIGraphBuilder.AggressiveArchetypePath);
                ConfigureInstanceAndAgent(
                    instanceConfig,
                    agent,
                    root,
                    shellGraph,
                    brainGraph: aggressiveBrain,
                    phaseTransitionVerb: null,
                    idleVerb: patrol,
                    aggroRange: 10f,
                    meleeRange: 1.6f,
                    longRange: 6f,
                    lowHealthThreshold: 0.25f,
                    restDuration: 0.8f);

                PrefabUtility.SaveAsPrefabAsset(root, MeleeEnemyPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireFlankerEnemy(
            ScriptableSignalBus signalBus,
            ScriptablePlayerService playerService,
            Material telegraphMat)
        {
            EnsureFlankerPrefabExists();
            var root = PrefabUtility.LoadPrefabContents(FlankerEnemyPrefabPath);
            try
            {
                RemoveLegacyComponents(root);
                DestroyComponentIfPresent<MeleeSlashBehaviour>(root);

                var gfx = root.transform.Find("GFX");
                var bodyRenderer = ActiveBodyRenderer(gfx);
                var slashVisual = root.transform.Find("SlashVisual");
                var slashRenderer = slashVisual != null ? slashVisual.GetComponent<Renderer>() : null;
                var telegraphVisual = EnsureTelegraphVisualChild(root.transform, telegraphMat);
                var telegraphRenderer = telegraphVisual.GetComponent<Renderer>();

                var movement = GetOrAdd<CharacterMovementController>(root);
                var motor = root.GetComponent("KinematicCharacterMotor");
                var moveModule = GetOrAdd<MoveModule>(root);
                var jumpModule = GetOrAdd<JumpModule>(root);
                var bridge = GetOrAdd<AICommandBridge>(root);
                var motionModule = GetOrAdd<AIMotionModule>(root);
                GetOrAdd<StuckSensor>(root);

                ConfigureMoveModule(moveModule, maxSpeed: 4.25f, sharpness: 15f, airAccel: 40f);
                ConfigureEnemyJump(jumpModule);
                ConfigureMovementController(movement, motor, bridge, gfx, ignoreOtherMotors: true, moveModule, motionModule, jumpModule);
                ConfigureBridgeAndMotion(bridge, motionModule, movement, moveModule, motor);

                var health = GetOrAdd<HealthBehaviour>(root);
                SetSerializedFloat(health, "baseMaximum", 100f);
                GetOrAdd<RiposteVulnerabilityBehaviour>(root);
                var killable = GetOrAdd<KillableBehaviour>(root);
                SetSerializedBool(killable, "destroyOnKill", false);

                var enemyDeath = GetOrAdd<EnemyDeath>(root);
                ConfigureEnemyDeath(enemyDeath, health, signalBus);

                var gold = GetOrAdd<EnemyGoldValue>(root);
                SetSerializedInt(gold, "amount", 2);
                var experience = GetOrAdd<ExperienceRewardBehaviour>(root);
                SetSerializedFloat(experience, "amount", 15f);

                var agent = GetOrAdd<BehaviorGraphAgent>(root);
                var targetSensor = GetOrAdd<PlayerTargetSensor>(root);
                var arenaSensor = GetOrAdd<ArenaBoundsSensor>(root);
                var phaseProfile = GetOrAdd<CombatPhaseProfile>(root);
                var phaseSensor = GetOrAdd<CombatPhaseSensor>(root);
                var squadSensor = GetOrAdd<SquadMemberSensor>(root);
                var instanceConfig = GetOrAdd<AIEntityInstanceConfig>(root);

                ConfigureSensors(agent, targetSensor, arenaSensor, phaseSensor, squadSensor, phaseProfile,
                    movement, health, playerService, arenaFallbackHalfWidth: 10f, arenaEdgeMargin: 1.0f);
                phaseProfile.Configure(0.8f, CombatPhaseProfile.CreateFlatDefaults());
                EditorUtility.SetDirty(phaseProfile);

                var telegraph = GetOrAdd<AttackTelegraphVisual>(root);
                ConfigureTelegraphVisual(telegraph, telegraphVisual, telegraphRenderer);

                var feedback = GetOrAdd<AttackActiveFeedback>(root);
                ConfigureActiveFeedback(feedback, slashVisual, slashRenderer, bodyRenderer);

                var hitFlash = GetOrAdd<DamageHitFlash>(root);
                ConfigureHitFlash(hitFlash, health, signalBus);

                var patrol = GetOrAdd<PatrolBehaviour>(root);
                SetSerializedEnum(patrol, "facingPolicy", (int)VerbFacingPolicy.None);
                SetSerializedObjectRef(patrol, "commandBridge", bridge);
                SetSerializedObjectRef(patrol, "motionModule", motionModule);
                SetSerializedFloat(patrol, "patrolHalfWidth", 2f);
                SetSerializedInt(patrol, "initialFacingSign", 1);
                SetSerializedBool(patrol, "reverseOnWallHit", true);

                var chase = GetOrAdd<ChaseBehaviour>(root);
                SetSerializedObjectRef(chase, "commandBridge", bridge);
                SetSerializedObjectRef(chase, "targetSensor", targetSensor);
                SetSerializedFloat(chase, "defaultStoppingDistance", 1.5f);

                var flank = GetOrAdd<FlankStrikeBehaviour>(root);
                ConfigureCombatBase(flank, bridge, motionModule, targetSensor, arenaSensor, phaseProfile, telegraph, feedback, health);
                SetSerializedBool(flank, "isParryable", true);
                SetSerializedFloat(flank, "telegraphDuration", 0.6f);
                SetSerializedFloat(flank, "activeDuration", 0.25f);
                SetSerializedFloat(flank, "recoveryDuration", 0.35f);
                SetSerializedFloat(flank, "damage", 12f);
                SetSerializedVector3(flank, "hitboxSize", new Vector3(1.1f, 1.1f, 1f));
                SetSerializedVector3(flank, "hitboxOffset", new Vector3(0.75f, 0.7f, 0f));
                SetSerializedFloat(flank, "strikeDepth", 1.2f);
                SetSerializedFloat(flank, "approachStopDistance", 0.2f);

                var shellGraph = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(AIGraphBuilder.EntityShellGraphPath);
                var aggressiveBrain = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(AIGraphBuilder.AggressiveArchetypePath);
                ConfigureInstanceAndAgent(
                    instanceConfig,
                    agent,
                    root,
                    shellGraph,
                    brainGraph: aggressiveBrain,
                    phaseTransitionVerb: null,
                    idleVerb: patrol,
                    aggroRange: 10f,
                    meleeRange: 1.6f,
                    longRange: 6f,
                    lowHealthThreshold: 0.25f,
                    restDuration: 0.8f);

                PrefabUtility.SaveAsPrefabAsset(root, FlankerEnemyPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void EnsureFlankerPrefabExists()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(FlankerEnemyPrefabPath) != null)
            {
                return;
            }

            if (!AssetDatabase.CopyAsset(MeleeEnemyPrefabPath, FlankerEnemyPrefabPath))
            {
                throw new InvalidOperationException($"Failed to copy {MeleeEnemyPrefabPath} to {FlankerEnemyPrefabPath}.");
            }

            AssetDatabase.ImportAsset(FlankerEnemyPrefabPath);
        }

        private static void WireFlankerSpawnContent()
        {
            var flanker = AssetDatabase.LoadAssetAtPath<GameObject>(FlankerEnemyPrefabPath);
            var melee = AssetDatabase.LoadAssetAtPath<GameObject>(MeleeEnemyPrefabPath);
            if (flanker == null || melee == null)
            {
                throw new InvalidOperationException("Flanker or Melee prefab missing while wiring spawn content.");
            }

            var table = AssetDatabase.LoadAssetAtPath<SpawnTable>(SpawnTablePath);
            if (table == null)
            {
                throw new InvalidOperationException($"Missing spawn table at {SpawnTablePath}.");
            }

            UpsertSpawnEntry(table, flanker, cost: 2, priority: 1);

            var formation = AssetDatabase.LoadAssetAtPath<Formation>(FormationFlankPath);
            if (formation == null)
            {
                formation = ScriptableObject.CreateInstance<Formation>();
                AssetDatabase.CreateAsset(formation, FormationFlankPath);
            }

            SetFormationMembers(
                formation,
                new FormationMember { Prefab = flanker, Required = true, Ratio = 1 },
                new FormationMember { Prefab = melee, Required = false, Ratio = 1 });
            EditorUtility.SetDirty(formation);
            EditorUtility.SetDirty(table);

            var meleeFormation = AssetDatabase.LoadAssetAtPath<Formation>(FormationMeleePath);
            for (var i = 0; i < FlankCombatRoomPaths.Length; i++)
            {
                FieldFlankFormation(FlankCombatRoomPaths[i], formation, meleeFormation);
            }

            for (var i = 0; i < FlankWaveHostPrefabPaths.Length; i++)
            {
                FieldFlankFormationOnPrefab(FlankWaveHostPrefabPaths[i], formation, meleeFormation);
            }
        }

        private static void UpsertSpawnEntry(SpawnTable table, GameObject prefab, int cost, int priority)
        {
            var so = new SerializedObject(table);
            var entries = so.FindProperty("entries");
            for (var i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("Prefab").objectReferenceValue != prefab)
                {
                    continue;
                }

                entry.FindPropertyRelative("Cost").intValue = cost;
                entry.FindPropertyRelative("Priority").intValue = priority;
                so.ApplyModifiedPropertiesWithoutUndo();
                return;
            }

            entries.arraySize++;
            var created = entries.GetArrayElementAtIndex(entries.arraySize - 1);
            created.FindPropertyRelative("Prefab").objectReferenceValue = prefab;
            created.FindPropertyRelative("Cost").intValue = cost;
            created.FindPropertyRelative("Priority").intValue = priority;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFormationMembers(Formation formation, params FormationMember[] members)
        {
            var so = new SerializedObject(formation);
            var array = so.FindProperty("members");
            array.arraySize = members.Length;
            for (var i = 0; i < members.Length; i++)
            {
                var element = array.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("Prefab").objectReferenceValue = members[i].Prefab;
                element.FindPropertyRelative("Required").boolValue = members[i].Required;
                element.FindPropertyRelative("Ratio").intValue = members[i].Ratio;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void FieldFlankFormation(string scenePath, Formation flankFormation, Formation meleeFormation)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var director = UnityEngine.Object.FindAnyObjectByType<RoomWaveDirector>();
            if (director == null)
            {
                throw new InvalidOperationException($"No RoomWaveDirector in {scenePath}.");
            }

            // Reload after the scene switch; some rooms otherwise keep a stale null slot.
            flankFormation = AssetDatabase.LoadAssetAtPath<Formation>(FormationFlankPath);
            meleeFormation = AssetDatabase.LoadAssetAtPath<Formation>(FormationMeleePath);
            if (flankFormation == null || meleeFormation == null)
            {
                throw new InvalidOperationException(
                    $"Missing formation assets while fielding {scenePath}.");
            }

            AssignFlankFormations(director, flankFormation, meleeFormation);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }

        private static void FieldFlankFormationOnPrefab(
            string prefabPath,
            Formation flankFormation,
            Formation meleeFormation)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var director = root.GetComponentInChildren<RoomWaveDirector>(true);
                if (director == null)
                {
                    throw new InvalidOperationException($"No RoomWaveDirector in {prefabPath}.");
                }

                AssignFlankFormations(director, flankFormation, meleeFormation);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AssignFlankFormations(
            RoomWaveDirector director,
            Formation flankFormation,
            Formation meleeFormation)
        {
            var so = new SerializedObject(director);
            var formations = so.FindProperty("formations");
            formations.ClearArray();
            formations.InsertArrayElementAtIndex(0);
            formations.InsertArrayElementAtIndex(1);
            formations.GetArrayElementAtIndex(0).objectReferenceValue = meleeFormation;
            formations.GetArrayElementAtIndex(1).objectReferenceValue = flankFormation;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(director);
        }

        private static void DestroyComponentIfPresent<T>(GameObject root)
            where T : Component
        {
            var component = root.GetComponent<T>();
            if (component != null)
            {
                UnityEngine.Object.DestroyImmediate(component, true);
            }
        }

        private static void WireElite(
            ScriptableSignalBus signalBus,
            ScriptablePlayerService playerService,
            Material telegraphMat)
        {
            var root = PrefabUtility.LoadPrefabContents(ElitePrefabPath);
            try
            {
                RemoveLegacyComponents(root);

                // Normalize root scale to (1, 1, 1) so KCC motor geometry stays unscaled,
                // moving the 1.35 scale onto GFX and matching collider dimensions.
                root.transform.localScale = Vector3.one;
                var gfx = root.transform.Find("GFX");
                if (gfx != null)
                {
                    gfx.localPosition = new Vector3(0f, 1.35f, 0f);
                    gfx.localScale = new Vector3(1.35f, 1.35f, 1.35f);
                }

                var bodyRenderer = gfx != null ? gfx.GetComponentInChildren<Renderer>(true) : null;
                var telegraphVisual = EnsureTelegraphVisualChild(root.transform, telegraphMat);
                var telegraphRenderer = telegraphVisual.GetComponent<Renderer>();

                var capsule = GetOrAdd<CapsuleCollider>(root);
                capsule.radius = 0.7425f;
                capsule.height = 2.97f;
                capsule.center = new Vector3(0f, 1.485f, 0f);

                var movement = GetOrAdd<CharacterMovementController>(root);
                var motor = root.GetComponent("KinematicCharacterMotor");
                ConfigureMotor(motor, capsule, radius: 0.7425f, height: 2.97f, yOffset: 1.485f);

                var moveModule = GetOrAdd<MoveModule>(root);
                var jumpModule = GetOrAdd<JumpModule>(root);
                var bridge = GetOrAdd<AICommandBridge>(root);
                var motionModule = GetOrAdd<AIMotionModule>(root);
                GetOrAdd<StuckSensor>(root);

                ConfigureMoveModule(moveModule, maxSpeed: 5.5f, sharpness: 15f, airAccel: 40f);
                ConfigureEnemyJump(jumpModule);
                ConfigureMovementController(movement, motor, bridge, gfx, ignoreOtherMotors: true, moveModule, motionModule, jumpModule);
                ConfigureBridgeAndMotion(bridge, motionModule, movement, moveModule, motor);

                var health = GetOrAdd<HealthBehaviour>(root);
                GetOrAdd<RiposteVulnerabilityBehaviour>(root);
                var killable = GetOrAdd<KillableBehaviour>(root);
                SetSerializedBool(killable, "destroyOnKill", false);

                var enemyDeath = GetOrAdd<EnemyDeath>(root);
                ConfigureEnemyDeath(enemyDeath, health, signalBus);

                var agent = GetOrAdd<BehaviorGraphAgent>(root);
                var targetSensor = GetOrAdd<PlayerTargetSensor>(root);
                var arenaSensor = GetOrAdd<ArenaBoundsSensor>(root);
                var phaseProfile = GetOrAdd<CombatPhaseProfile>(root);
                var phaseSensor = GetOrAdd<CombatPhaseSensor>(root);
                var squadSensor = GetOrAdd<SquadMemberSensor>(root);
                var instanceConfig = GetOrAdd<AIEntityInstanceConfig>(root);

                ConfigureSensors(agent, targetSensor, arenaSensor, phaseSensor, squadSensor, phaseProfile,
                    movement, health, playerService, arenaFallbackHalfWidth: 14f, arenaEdgeMargin: 1.5f);
                phaseProfile.Configure(1.1f, CombatPhaseProfile.CreateEliteDefaults());
                EditorUtility.SetDirty(phaseProfile);

                var telegraph = GetOrAdd<AttackTelegraphVisual>(root);
                ConfigureTelegraphVisual(telegraph, telegraphVisual, telegraphRenderer);

                var feedback = GetOrAdd<AttackActiveFeedback>(root);
                ConfigureActiveFeedback(feedback, activeVisual: null, activeRenderer: null, bodyRenderer);

                var hitFlash = GetOrAdd<DamageHitFlash>(root);
                ConfigureHitFlash(hitFlash, health, signalBus);

                var chase = GetOrAdd<ChaseBehaviour>(root);
                SetSerializedObjectRef(chase, "commandBridge", bridge);
                SetSerializedObjectRef(chase, "targetSensor", targetSensor);
                SetSerializedFloat(chase, "defaultStoppingDistance", 2.8f);

                var slash = GetOrAdd<MeleeSlashBehaviour>(root);
                ConfigureCombatBase(slash, bridge, motionModule, targetSensor, arenaSensor, phaseProfile, telegraph, feedback, health);
                SetSerializedBool(slash, "isParryable", true);
                SetSerializedFloat(slash, "telegraphDuration", 0.65f);
                SetSerializedFloat(slash, "activeDuration", 0.2f);
                SetSerializedFloat(slash, "recoveryDuration", 0.45f);
                SetSerializedFloat(slash, "damage", 12f);
                SetSerializedVector3(slash, "hitboxSize", new Vector3(2.2f, 1.8f, 1.2f));
                SetSerializedVector3(slash, "hitboxOffset", new Vector3(1.3f, 1.2f, 0f));
                SetSerializedFloat(slash, "lungeDistance", 1.8f);
                SetSerializedBool(slash, "lungeOnFirstSwipe", false);
                SetSerializedInt(slash, "baseSwipeCount", 2);
                SetSerializedBool(slash, "usePhaseSwipeCount", true);

                var charge = GetOrAdd<ChargeAttackBehaviour>(root);
                ConfigureCombatBase(charge, bridge, motionModule, targetSensor, arenaSensor, phaseProfile, telegraph, feedback, health);
                SetSerializedFloat(charge, "telegraphDuration", 1.1f);
                SetSerializedFloat(charge, "chargeSpeed", 24f);
                SetSerializedFloat(charge, "chargeDistance", 9f);
                SetSerializedFloat(charge, "recoveryDuration", 0.9f);
                SetSerializedFloat(charge, "damage", 12f);
                SetSerializedVector3(charge, "hitboxSize", new Vector3(2.4f, 2.2f, 1.2f));
                SetSerializedVector3(charge, "hitboxOffset", new Vector3(0f, 1.2f, 0f));
                SetSerializedBool(charge, "usePhaseDistanceScale", true);

                var slam = GetOrAdd<GroundSlamBehaviour>(root);
                ConfigureCombatBase(slam, bridge, motionModule, targetSensor, arenaSensor, phaseProfile, telegraph, feedback, health);
                SetSerializedFloat(slam, "telegraphDuration", 1f);
                SetSerializedFloat(slam, "activeDuration", 0.25f);
                SetSerializedFloat(slam, "recoveryDuration", 0.7f);
                SetSerializedFloat(slam, "damage", 14f);
                SetSerializedVector3(slam, "hitboxSize", new Vector3(3.2f, 1.2f, 1.5f));
                SetSerializedFloat(slam, "slamHeight", 0.6f);

                var leap = GetOrAdd<LeapSlamBehaviour>(root);
                ConfigureCombatBase(leap, bridge, motionModule, targetSensor, arenaSensor, phaseProfile, telegraph, feedback, health);
                SetSerializedFloat(leap, "telegraphDuration", 1f);
                SetSerializedFloat(leap, "airDuration", 0.55f);
                SetSerializedFloat(leap, "recoveryDuration", 0.9f);
                SetSerializedFloat(leap, "jumpHeight", 3.5f);
                SetSerializedFloat(leap, "damage", 16f);
                SetSerializedVector3(leap, "landingHitboxSize", new Vector3(4.2f, 1.4f, 1.5f));
                SetSerializedFloat(leap, "slamHeight", 0.6f);
                SetSerializedBool(leap, "usePhaseJumpCount", true);

                var shellGraph = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(AIGraphBuilder.EntityShellGraphPath);
                var eliteBrain = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(AIGraphBuilder.EliteBrainPath);
                ConfigureInstanceAndAgent(
                    instanceConfig,
                    agent,
                    root,
                    shellGraph,
                    brainGraph: eliteBrain,
                    phaseTransitionVerb: leap,
                    idleVerb: null,
                    aggroRange: 40f,
                    meleeRange: 3.2f,
                    longRange: 9f,
                    lowHealthThreshold: 0.25f,
                    restDuration: 1.1f);

                PrefabUtility.SaveAsPrefabAsset(root, ElitePrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireBoss(
            ScriptableSignalBus signalBus,
            ScriptablePlayerService playerService,
            Material telegraphMat)
        {
            var root = PrefabUtility.LoadPrefabContents(BossPrefabPath);
            try
            {
                RemoveLegacyComponents(root);

                var gfx = root.transform.Find("GFX");
                var bodyRenderer = gfx != null ? gfx.GetComponentInChildren<Renderer>(true) : null;
                var telegraphVisual = EnsureTelegraphVisualChild(root.transform, telegraphMat);
                var telegraphRenderer = telegraphVisual.GetComponent<Renderer>();

                var capsule = GetOrAdd<CapsuleCollider>(root);
                capsule.radius = 0.7f;
                capsule.height = 2.4f;
                capsule.center = new Vector3(0f, 1.2f, 0f);

                var movement = GetOrAdd<CharacterMovementController>(root);
                var motor = root.GetComponent("KinematicCharacterMotor");
                ConfigureMotor(motor, capsule, radius: 0.7f, height: 2.4f, yOffset: 1.2f);

                var moveModule = GetOrAdd<MoveModule>(root);
                var jumpModule = GetOrAdd<JumpModule>(root);
                var bridge = GetOrAdd<AICommandBridge>(root);
                var motionModule = GetOrAdd<AIMotionModule>(root);
                GetOrAdd<StuckSensor>(root);

                ConfigureMoveModule(moveModule, maxSpeed: 6f, sharpness: 15f, airAccel: 40f);
                ConfigureEnemyJump(jumpModule);
                ConfigureMovementController(movement, motor, bridge, gfx, ignoreOtherMotors: true, moveModule, motionModule, jumpModule);
                ConfigureBridgeAndMotion(bridge, motionModule, movement, moveModule, motor);

                var health = GetOrAdd<HealthBehaviour>(root);
                GetOrAdd<RiposteVulnerabilityBehaviour>(root);
                var killable = GetOrAdd<KillableBehaviour>(root);
                SetSerializedBool(killable, "destroyOnKill", false);

                var enemyDeath = GetOrAdd<EnemyDeath>(root);
                ConfigureEnemyDeath(enemyDeath, health, signalBus);

                var agent = GetOrAdd<BehaviorGraphAgent>(root);
                var targetSensor = GetOrAdd<PlayerTargetSensor>(root);
                var arenaSensor = GetOrAdd<ArenaBoundsSensor>(root);
                var phaseProfile = GetOrAdd<CombatPhaseProfile>(root);
                var phaseSensor = GetOrAdd<CombatPhaseSensor>(root);
                var squadSensor = GetOrAdd<SquadMemberSensor>(root);
                var instanceConfig = GetOrAdd<AIEntityInstanceConfig>(root);

                ConfigureSensors(agent, targetSensor, arenaSensor, phaseSensor, squadSensor, phaseProfile,
                    movement, health, playerService, arenaFallbackHalfWidth: 14f, arenaEdgeMargin: 1.5f);
                phaseProfile.Configure(1.2f, CombatPhaseProfile.CreateBossDefaults());
                EditorUtility.SetDirty(phaseProfile);

                var telegraph = GetOrAdd<AttackTelegraphVisual>(root);
                ConfigureTelegraphVisual(telegraph, telegraphVisual, telegraphRenderer);

                var feedback = GetOrAdd<AttackActiveFeedback>(root);
                ConfigureActiveFeedback(feedback, activeVisual: null, activeRenderer: null, bodyRenderer);

                var hitFlash = GetOrAdd<DamageHitFlash>(root);
                ConfigureHitFlash(hitFlash, health, signalBus);

                var chase = GetOrAdd<ChaseBehaviour>(root);
                SetSerializedObjectRef(chase, "commandBridge", bridge);
                SetSerializedObjectRef(chase, "targetSensor", targetSensor);
                SetSerializedFloat(chase, "defaultStoppingDistance", 3f);

                var slash = GetOrAdd<MeleeSlashBehaviour>(root);
                ConfigureCombatBase(slash, bridge, motionModule, targetSensor, arenaSensor, phaseProfile, telegraph, feedback, health);
                SetSerializedBool(slash, "isParryable", true);
                SetSerializedFloat(slash, "telegraphDuration", 0.55f);
                SetSerializedFloat(slash, "activeDuration", 0.2f);
                SetSerializedFloat(slash, "recoveryDuration", 0.35f);
                SetSerializedFloat(slash, "damage", 15f);
                SetSerializedVector3(slash, "hitboxSize", new Vector3(2f, 1.6f, 1.2f));
                SetSerializedVector3(slash, "hitboxOffset", new Vector3(1.2f, 1f, 0f));
                SetSerializedFloat(slash, "lungeDistance", 2.2f);
                SetSerializedBool(slash, "lungeOnFirstSwipe", false);
                SetSerializedInt(slash, "baseSwipeCount", 2);
                SetSerializedBool(slash, "usePhaseSwipeCount", true);

                var charge = GetOrAdd<ChargeAttackBehaviour>(root);
                ConfigureCombatBase(charge, bridge, motionModule, targetSensor, arenaSensor, phaseProfile, telegraph, feedback, health);
                SetSerializedFloat(charge, "telegraphDuration", 1f);
                SetSerializedFloat(charge, "chargeSpeed", 24f);
                SetSerializedFloat(charge, "chargeDistance", 14f);
                SetSerializedFloat(charge, "recoveryDuration", 0.8f);
                SetSerializedFloat(charge, "damage", 18f);
                SetSerializedVector3(charge, "hitboxSize", new Vector3(2.2f, 1.8f, 1.2f));
                SetSerializedVector3(charge, "hitboxOffset", new Vector3(0f, 1f, 0f));
                SetSerializedBool(charge, "usePhaseDistanceScale", true);

                var slam = GetOrAdd<GroundSlamBehaviour>(root);
                ConfigureCombatBase(slam, bridge, motionModule, targetSensor, arenaSensor, phaseProfile, telegraph, feedback, health);
                SetSerializedFloat(slam, "telegraphDuration", 0.9f);
                SetSerializedFloat(slam, "activeDuration", 0.25f);
                SetSerializedFloat(slam, "recoveryDuration", 0.6f);
                SetSerializedFloat(slam, "damage", 20f);
                SetSerializedVector3(slam, "hitboxSize", new Vector3(3.5f, 1.2f, 1.5f));
                SetSerializedFloat(slam, "slamHeight", 0.6f);

                var leap = GetOrAdd<LeapSlamBehaviour>(root);
                ConfigureCombatBase(leap, bridge, motionModule, targetSensor, arenaSensor, phaseProfile, telegraph, feedback, health);
                SetSerializedFloat(leap, "telegraphDuration", 0.9f);
                SetSerializedFloat(leap, "airDuration", 0.55f);
                SetSerializedFloat(leap, "recoveryDuration", 0.9f);
                SetSerializedFloat(leap, "jumpHeight", 3.5f);
                SetSerializedFloat(leap, "damage", 22f);
                SetSerializedVector3(leap, "landingHitboxSize", new Vector3(5f, 1.4f, 1.5f));
                SetSerializedFloat(leap, "slamHeight", 0.6f);
                SetSerializedBool(leap, "usePhaseJumpCount", true);

                var barrage = GetOrAdd<SlamBarrageBehaviour>(root);
                ConfigureCombatBase(barrage, bridge, motionModule, targetSensor, arenaSensor, phaseProfile, telegraph, feedback, health);
                SetSerializedFloat(barrage, "telegraphDuration", 1.3f);
                SetSerializedFloat(barrage, "activeDuration", 0.35f);
                SetSerializedFloat(barrage, "recoveryDuration", 0.9f);
                SetSerializedFloat(barrage, "damage", 18f);
                SetSerializedVector3(barrage, "zoneSize", new Vector3(2.6f, 1.2f, 1.5f));
                SetSerializedFloat(barrage, "slamHeight", 0.6f);
                SetSerializedInt(barrage, "defaultZoneCount", 4);
                SetSerializedBool(barrage, "usePhaseZoneCount", true);

                var beam = GetOrAdd<BeamAttackBehaviour>(root);
                ConfigureCombatBase(beam, bridge, motionModule, targetSensor, arenaSensor, phaseProfile, telegraph, feedback, health);
                SetSerializedFloat(beam, "telegraphDuration", 1.1f);
                SetSerializedFloat(beam, "activeDuration", 0.35f);
                SetSerializedFloat(beam, "recoveryDuration", 0.7f);
                SetSerializedFloat(beam, "damage", 16f);
                SetSerializedFloat(beam, "beamHeight", 0.9f);
                SetSerializedFloat(beam, "beamThickness", 1f);
                SetSerializedFloat(beam, "beamDepth", 1.2f);
                SetSerializedBool(beam, "usePhaseSweepCount", true);

                var warp = GetOrAdd<WarpBehaviour>(root);
                ConfigureCombatBase(warp, bridge, motionModule, targetSensor, arenaSensor, phaseProfile, telegraph, feedback, health);
                SetSerializedFloat(warp, "telegraphDuration", 0.6f);
                SetSerializedFloat(warp, "activeDuration", 0.1f);
                SetSerializedFloat(warp, "recoveryDuration", 0.15f);
                SetSerializedFloat(warp, "warpBehindOffset", 2.2f);
                SetSerializedVector3(warp, "markerSize", new Vector3(1.4f, 2.2f, 1.2f));

                var shellGraph = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(AIGraphBuilder.EntityShellGraphPath);
                var bossBrain = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(AIGraphBuilder.BossBrainPath);
                ConfigureInstanceAndAgent(
                    instanceConfig,
                    agent,
                    root,
                    shellGraph,
                    brainGraph: bossBrain,
                    phaseTransitionVerb: barrage,
                    idleVerb: null,
                    aggroRange: 50f,
                    meleeRange: 3.5f,
                    longRange: 9.5f,
                    lowHealthThreshold: 0.25f,
                    restDuration: 1.2f);

                var activator = GetOrAdd<BossEncounterActivator>(root);
                SetSerializedObjectRef(activator, "playerService", playerService);
                SetSerializedObjectRef(activator, "signalBus", signalBus);
                SetSerializedObjectRefArray(activator, "combatBehaviours", new UnityEngine.Object[]
                {
                    agent,
                    targetSensor,
                    arenaSensor,
                    phaseSensor,
                    squadSensor,
                });

                PrefabUtility.SaveAsPrefabAsset(root, BossPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void RemoveLegacyComponents(GameObject root)
        {
            var transforms = root.GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < transforms.Length; i++)
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(transforms[i].gameObject);
            }

            var behaviours = root.GetComponents<MonoBehaviour>();
            for (var i = 0; i < behaviours.Length; i++)
            {
                var mb = behaviours[i];
                if (mb == null)
                {
                    continue;
                }

                var fullName = mb.GetType().FullName;
                if (!string.IsNullOrEmpty(fullName) && LegacyComponentTypeNames.Contains(fullName))
                {
                    UnityEngine.Object.DestroyImmediate(mb, allowDestroyingAssets: true);
                }
            }
        }

        private static Transform EnsureTelegraphVisualChild(Transform parent, Material telegraphMat)
        {
            var existing = parent.Find("TelegraphVisual");
            if (existing != null)
            {
                existing.gameObject.SetActive(false);
                return existing;
            }

            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "TelegraphVisual";
            var col = cube.GetComponent<Collider>();
            if (col != null)
            {
                UnityEngine.Object.DestroyImmediate(col, allowDestroyingAssets: true);
            }

            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = Vector3.zero;
            cube.transform.localScale = Vector3.one;
            var renderer = cube.GetComponent<MeshRenderer>();
            if (renderer != null && telegraphMat != null)
            {
                renderer.sharedMaterial = telegraphMat;
            }

            cube.SetActive(false);
            return cube.transform;
        }

        private static void ConfigureMotor(
            Component motor,
            CapsuleCollider capsule,
            float radius,
            float height,
            float yOffset)
        {
            var so = new SerializedObject(motor);
            so.FindProperty("Capsule").objectReferenceValue = capsule;
            so.FindProperty("CapsuleRadius").floatValue = radius;
            so.FindProperty("CapsuleHeight").floatValue = height;
            so.FindProperty("CapsuleYOffset").floatValue = yOffset;
            so.FindProperty("MaxStableSlopeAngle").floatValue = 60f;
            so.FindProperty("StepHandling").enumValueIndex = 1; // Standard
            so.FindProperty("MaxStepHeight").floatValue = 0.5f;
            so.FindProperty("HasPlanarConstraint").boolValue = true;
            so.FindProperty("PlanarConstraintAxis").vector3Value = new Vector3(0f, 0f, 1f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureMoveModule(MoveModule moveModule, float maxSpeed, float sharpness, float airAccel)
        {
            var so = new SerializedObject(moveModule);
            so.FindProperty("MaxStableSpeed").floatValue = maxSpeed;
            so.FindProperty("StableMovementSharpness").floatValue = sharpness;
            so.FindProperty("AirAcceleration").floatValue = airAccel;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureEnemyJump(JumpModule jumpModule)
        {
            var so = new SerializedObject(jumpModule);
            so.FindProperty("JumpSpeed").floatValue = 12f;
            so.FindProperty("AirJumpSpeed").floatValue = 12f;
            so.FindProperty("MaxAirJumps").intValue = 1;
            so.FindProperty("AllowAirJump").boolValue = true;
            so.FindProperty("AllowWallJump").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureMovementController(
            CharacterMovementController movement,
            Component motor,
            AICommandBridge bridge,
            Transform meshRoot,
            bool ignoreOtherMotors,
            MoveModule moveModule,
            AIMotionModule motionModule,
            JumpModule jumpModule)
        {
            var so = new SerializedObject(movement);
            so.FindProperty("gravity").vector3Value = new Vector3(0f, -30f, 0f);
            so.FindProperty("motor").objectReferenceValue = motor;
            so.FindProperty("input").objectReferenceValue = bridge;
            so.FindProperty("meshRoot").objectReferenceValue = meshRoot;
            so.FindProperty("ignoreOtherCharacterMotors").boolValue = ignoreOtherMotors;

            var modulesProp = so.FindProperty("modules");
            modulesProp.arraySize = 3;
            modulesProp.GetArrayElementAtIndex(0).objectReferenceValue = moveModule;
            modulesProp.GetArrayElementAtIndex(1).objectReferenceValue = motionModule;
            modulesProp.GetArrayElementAtIndex(2).objectReferenceValue = jumpModule;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureBridgeAndMotion(
            AICommandBridge bridge,
            AIMotionModule motionModule,
            CharacterMovementController movement,
            MoveModule moveModule,
            Component motor)
        {
            SetSerializedObjectRef(bridge, "movementController", movement);
            SetSerializedObjectRef(bridge, "moveModule", moveModule);

            SetSerializedObjectRef(motionModule, "movementController", movement);
            SetSerializedObjectRef(motionModule, "motor", motor);
        }

        private static void ConfigureEnemyDeath(
            EnemyDeath enemyDeath,
            HealthBehaviour health,
            ScriptableSignalBus signalBus)
        {
            SetSerializedObjectRef(enemyDeath, "healthBehaviour", health);
            SetSerializedObjectRef(enemyDeath, "signalBus", signalBus);
        }

        private static void ConfigureSensors(
            BehaviorGraphAgent agent,
            PlayerTargetSensor targetSensor,
            ArenaBoundsSensor arenaSensor,
            CombatPhaseSensor phaseSensor,
            SquadMemberSensor squadSensor,
            CombatPhaseProfile phaseProfile,
            CharacterMovementController movement,
            HealthBehaviour health,
            ScriptablePlayerService playerService,
            float arenaFallbackHalfWidth,
            float arenaEdgeMargin)
        {
            SetSerializedObjectRef(targetSensor, "behaviorAgent", agent);
            SetSerializedObjectRef(targetSensor, "playerService", playerService);

            SetSerializedObjectRef(arenaSensor, "behaviorAgent", agent);
            SetSerializedObjectRef(arenaSensor, "playerTargetSensor", targetSensor);
            SetSerializedObjectRef(arenaSensor, "movementController", movement);
            SetSerializedFloat(arenaSensor, "arenaFallbackHalfWidth", arenaFallbackHalfWidth);
            SetSerializedFloat(arenaSensor, "arenaEdgeMargin", arenaEdgeMargin);

            SetSerializedObjectRef(phaseSensor, "behaviorAgent", agent);
            SetSerializedObjectRef(phaseSensor, "healthBehaviour", health);
            SetSerializedObjectRef(phaseSensor, "phaseProfile", phaseProfile);

            SetSerializedObjectRef(squadSensor, "behaviorAgent", agent);
            SetSerializedObjectRef(squadSensor, "targetSensor", targetSensor);
            SetSerializedObjectRef(squadSensor, "healthBehaviour", health);
        }

        private static void ConfigureTelegraphVisual(
            AttackTelegraphVisual telegraph,
            Transform visual,
            Renderer visualRenderer)
        {
            SetSerializedObjectRef(telegraph, "visualRoot", visual);
            SetSerializedObjectRef(telegraph, "visualRenderer", visualRenderer);
        }

        private static Renderer ActiveBodyRenderer(Transform gfx)
        {
            if (gfx == null)
            {
                return null;
            }

            var renderers = gfx.GetComponentsInChildren<Renderer>(false);
            for (var i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (renderer != null && renderer.enabled)
                {
                    return renderer;
                }
            }

            return null;
        }

        private static void ConfigureActiveFeedback(
            AttackActiveFeedback feedback,
            Transform activeVisual,
            Renderer activeRenderer,
            Renderer bodyRenderer)
        {
            SetSerializedObjectRef(feedback, "activeVisual", activeVisual);
            SetSerializedObjectRef(feedback, "activeRenderer", activeRenderer);
            SetSerializedObjectRefArray(
                feedback,
                "bodyRenderers",
                bodyRenderer != null ? new UnityEngine.Object[] { bodyRenderer } : Array.Empty<UnityEngine.Object>());
        }

        private static void ConfigureHitFlash(
            DamageHitFlash hitFlash,
            HealthBehaviour health,
            ScriptableSignalBus signalBus)
        {
            SetSerializedObjectRef(hitFlash, "healthBehaviour", health);
            SetSerializedObjectRef(hitFlash, "signalBus", signalBus);
            var collected = DamageHitFlash.Collect(hitFlash);
            var renderers = new UnityEngine.Object[collected.Length];
            for (var i = 0; i < collected.Length; i++)
            {
                renderers[i] = collected[i];
            }

            SetSerializedObjectRefArray(hitFlash, "renderers", renderers);
        }

        private static void ConfigureCombatBase(
            AICombatBehaviourBase behaviour,
            AICommandBridge bridge,
            AIMotionModule motionModule,
            PlayerTargetSensor targetSensor,
            ArenaBoundsSensor arenaSensor,
            CombatPhaseProfile phaseProfile,
            AttackTelegraphVisual telegraph,
            AttackActiveFeedback feedback,
            HealthBehaviour selfHealth)
        {
            SetSerializedEnum(behaviour, "facingPolicy", (int)VerbFacingPolicy.FacePlayerTarget);
            SetSerializedObjectRef(behaviour, "commandBridge", bridge);
            SetSerializedObjectRef(behaviour, "motionModule", motionModule);
            SetSerializedObjectRef(behaviour, "targetSensor", targetSensor);
            SetSerializedObjectRef(behaviour, "arenaBoundsSensor", arenaSensor);
            SetSerializedObjectRef(behaviour, "phaseProfile", phaseProfile);
            SetSerializedObjectRef(behaviour, "telegraphVisual", telegraph);
            SetSerializedObjectRef(behaviour, "attackFeedback", feedback);
            SetSerializedObjectRef(behaviour, "selfHealth", selfHealth);
            SetSerializedFloat(behaviour, "preImpactDefenseWindow", 0.35f);
            var windowIndicator = GetOrAdd<ParryWindowIndicator>(behaviour.gameObject);
            SetSerializedObjectRef(behaviour, "parryWindowIndicator", windowIndicator);
        }

        /// <summary>
        /// Point the enemy prefabs at the runtime graphs from the latest rebuild
        /// and rewrite blackboard overrides onto the new variable ids.
        /// Keeps each prefab's existing verb slots and combat ranges.
        /// </summary>
        public static void RelinkBehaviorGraphs()
        {
            var shell = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(AIGraphBuilder.EntityShellGraphPath);
            var aggressive = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(AIGraphBuilder.AggressiveArchetypePath);
            var eliteBrain = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(AIGraphBuilder.EliteBrainPath);
            var bossBrain = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(AIGraphBuilder.BossBrainPath);
            if (shell == null || aggressive == null || eliteBrain == null || bossBrain == null)
            {
                Debug.LogError(
                    "[AIPrefabWirer] Relink skipped. A runtime behavior graph failed to load " +
                    $"(shell={shell != null}, aggressive={aggressive != null}, elite={eliteBrain != null}, boss={bossBrain != null}).");
                return;
            }

            RelinkPrefab(MeleeEnemyPrefabPath, shell, aggressive);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(FlankerEnemyPrefabPath) != null)
            {
                RelinkPrefab(FlankerEnemyPrefabPath, shell, aggressive);
            }

            RelinkPrefab(ElitePrefabPath, shell, eliteBrain);
            RelinkPrefab(BossPrefabPath, shell, bossBrain);
            var rangedBrain = AssetDatabase.LoadAssetAtPath<BehaviorGraph>(AIGraphBuilder.RangedChaffArchetypePath);
            if (rangedBrain != null && AssetDatabase.LoadAssetAtPath<GameObject>(RangedEnemyPrefabPath) != null)
            {
                RelinkPrefab(RangedEnemyPrefabPath, shell, rangedBrain);
            }

            AssetDatabase.SaveAssets();
        }

        private static void RelinkPrefab(string prefabPath, BehaviorGraph shellGraph, BehaviorGraph brainGraph)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var agent = root.GetComponent<BehaviorGraphAgent>();
                var instanceConfig = root.GetComponent<AIEntityInstanceConfig>();
                if (agent == null || instanceConfig == null)
                {
                    Debug.LogError($"[AIPrefabWirer] {prefabPath} is missing its behavior agent or instance config.");
                    return;
                }

                ConfigureInstanceAndAgent(
                    instanceConfig,
                    agent,
                    root,
                    shellGraph,
                    brainGraph,
                    instanceConfig.PhaseTransitionVerb,
                    instanceConfig.IdleVerb,
                    instanceConfig.AggroDetectionRange,
                    instanceConfig.MeleeAttackRange,
                    instanceConfig.LongAttackRange,
                    instanceConfig.LowHealthThreshold,
                    instanceConfig.RecoveryRestDuration,
                    instanceConfig.SupportVerb,
                    instanceConfig.DetonateVerb);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ConfigureInstanceAndAgent(
            AIEntityInstanceConfig instanceConfig,
            BehaviorGraphAgent agent,
            GameObject root,
            BehaviorGraph shellGraph,
            BehaviorGraph brainGraph,
            AIVerbBase phaseTransitionVerb,
            AIVerbBase idleVerb,
            float aggroRange,
            float meleeRange,
            float longRange,
            float lowHealthThreshold,
            float restDuration,
            AIVerbBase supportVerb = null,
            AIVerbBase detonateVerb = null)
        {
            SetSerializedObjectRef(instanceConfig, "behaviorAgent", agent);
            SetSerializedObjectRef(instanceConfig, "brainGraph", brainGraph);
            SetSerializedObjectRef(instanceConfig, "phaseTransitionVerb", phaseTransitionVerb);
            SetSerializedObjectRef(instanceConfig, "idleVerb", idleVerb);
            SetSerializedObjectRef(instanceConfig, "supportVerb", supportVerb);
            SetSerializedObjectRef(instanceConfig, "detonateVerb", detonateVerb);
            SetSerializedFloat(instanceConfig, "aggroDetectionRange", aggroRange);
            SetSerializedFloat(instanceConfig, "meleeAttackRange", meleeRange);
            SetSerializedFloat(instanceConfig, "longAttackRange", longRange);
            SetSerializedFloat(instanceConfig, "lowHealthThreshold", lowHealthThreshold);
            SetSerializedFloat(instanceConfig, "recoveryRestDuration", restDuration);

            // Purge stale serialized Blackboard overrides (e.g. removed variable types) before re-binding.
            var agentSo = new SerializedObject(agent);
            var overridesProp = agentSo.FindProperty("m_BlackboardVariableOverridesList");
            if (overridesProp != null && overridesProp.isArray)
            {
                overridesProp.arraySize = 0;
                agentSo.ApplyModifiedPropertiesWithoutUndo();
            }

            agent.Graph = shellGraph;
            agent.SetVariableValue(AIBlackboardVariableNames.Self, root);
            agent.SetVariableValue(AIBlackboardVariableNames.BrainGraph, brainGraph);
            agent.SetVariableValue(AIBlackboardVariableNames.PhaseTransitionVerb, phaseTransitionVerb);
            agent.SetVariableValue(AIBlackboardVariableNames.IdleVerb, idleVerb);
            agent.SetVariableValue(AIBlackboardVariableNames.SupportVerb, supportVerb);
            agent.SetVariableValue(AIBlackboardVariableNames.DetonateVerb, detonateVerb);
            agent.SetVariableValue(AIBlackboardVariableNames.AggroDetectionRange, aggroRange);
            agent.SetVariableValue(AIBlackboardVariableNames.MeleeAttackRange, meleeRange);
            agent.SetVariableValue(AIBlackboardVariableNames.LongAttackRange, longRange);
            agent.SetVariableValue(AIBlackboardVariableNames.LowHealthThreshold, lowHealthThreshold);
            agent.SetVariableValue(AIBlackboardVariableNames.RecoveryRestDuration, restDuration);
            EditorUtility.SetDirty(agent);
            EditorUtility.SetDirty(instanceConfig);
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var existing = go.GetComponent<T>();
            return existing != null ? existing : go.AddComponent<T>();
        }

        private static T LoadAssetByGuid<T>(string guid) where T : UnityEngine.Object
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<T>(path);
        }

        private static void SetSerializedObjectRef(UnityEngine.Object target, string propName, UnityEngine.Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(propName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetSerializedObjectRefArray(UnityEngine.Object target, string propName, UnityEngine.Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(propName);
            if (prop != null && prop.isArray)
            {
                prop.arraySize = values.Length;
                for (var i = 0; i < values.Length; i++)
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
                }

                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetSerializedFloat(UnityEngine.Object target, string propName, float value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(propName);
            if (prop != null)
            {
                prop.floatValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetSerializedInt(UnityEngine.Object target, string propName, int value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(propName);
            if (prop != null)
            {
                prop.intValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetSerializedEnum(UnityEngine.Object target, string propName, int enumValue)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(propName);
            if (prop != null)
            {
                prop.enumValueIndex = enumValue;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetSerializedBool(UnityEngine.Object target, string propName, bool value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(propName);
            if (prop != null)
            {
                prop.boolValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetSerializedVector3(UnityEngine.Object target, string propName, Vector3 value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(propName);
            if (prop != null)
            {
                prop.vector3Value = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
#endif
