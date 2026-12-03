# Modular AI & Combat Architecture

All enemy archetypes (**Boss**, **Elite**, and **Horde** enemies such as `PatrolSlashEnemy`) share a unified modular AI architecture built on **Unity Behavior** (`com.unity.behavior`), **Kinematic Character Controller (KCC)**, **Reactive Sensors**, and **Composable AI Behaviour Components**.

## Layers

| Layer | Responsibility | Key Components / Assets |
| --- | --- | --- |
| **KCC Locomotion** | Physics-safe movement, gravity, wall clamping, charge velocity, leap arcs, and teleports | `CharacterMovementController`, `MoveModule`, `AICommandBridge`, `AIMotionModule` |
| **Sensors** | Resolve player target, probe arena bounds, evaluate phase thresholds, and update blackboard variables | `PlayerTargetSensor`, `ArenaBoundsSensor`, `CombatPhaseSensor`, `CombatPhaseProfile` |
| **Shared Blackboard** | Cross-graph reactive state (`PlayerTarget`, `DistanceToPlayer`, `IsPlayerElevated`, `DistanceToFacingWall`, `CurrentCombatPhase`, `CombatPhaseChanged`, `PendingPhaseTransition`, `LastExecutedMove`, tuning ranges) | `Assets/Runtime/AI/Graphs/AICombatBlackboard.asset` |
| **Behavior Graphs & Subgraphs** | Reactive decision trees, capability checks, de-aggro aborts, and phase transition interrupts | `EngageMeleeSubgraph`, `CloseQuartersPunishSubgraph`, `GapCloseTacticsSubgraph`, `RangedPressureSubgraph`, `PatrolSlashEnemyGraph`, `EliteCombatGraph`, `BossCombat` |
| **Behaviour Components** | Modular `IAIBehaviour` verbs and shared feedback/contact damage | `PatrolBehaviour`, `ChaseBehaviour`, `MeleeSlashBehaviour`, `ChargeAttackBehaviour`, `GroundSlamBehaviour`, `LeapSlamBehaviour`, `SlamBarrageBehaviour`, `BeamAttackBehaviour`, `WarpBehaviour`, `ContactDamageBehaviour`, `AttackTelegraphVisual`, `AttackActiveFeedback`, `DamageHitFlash` |

## Reusable Subgraphs

- **`EngageMeleeSubgraph`**: Chases the player into `MeleeAttackRange` (aborting if `DistanceToPlayer` exceeds `AggroDetectionRange`), faces the player, and executes `MeleeSlashAction`.
- **`CloseQuartersPunishSubgraph`**: Active inside `MeleeAttackRange`. Chooses between `GroundSlam`, corner-escape `Warp`, and `MeleeSlash` based on `HasBehaviourCapabilityCondition` and `NotLastExecutedMoveCondition`.
- **`GapCloseTacticsSubgraph`**: Active between `MeleeAttackRange` and `LongAttackRange`. Prefers `LeapSlam` if `IsPlayerElevated`, `ChargeAttack` if `DistanceToFacingWall >= 3.0`, or `LeapSlam`/`Warp` fallbacks.
- **`RangedPressureSubgraph`**: Active beyond `LongAttackRange`. Chooses among `BeamAttack`, `SlamBarrage`, `Warp`, and `LeapSlam`.

## Archetype Composition

- **`PatrolSlashEnemy.prefab`** (`PatrolSlashEnemyGraph.asset`): `PatrolBehaviour`, `ChaseBehaviour`, `MeleeSlashBehaviour` (1 swipe), `ContactDamageBehaviour`, flat 1-phase `CombatPhaseProfile`.
- **`Elite.prefab`** (`EliteCombatGraph.asset`): `ChaseBehaviour`, `MeleeSlashBehaviour`, `ChargeAttackBehaviour`, `GroundSlamBehaviour`, `LeapSlamBehaviour`, `ContactDamageBehaviour`, 2-phase `CombatPhaseProfile` (`PhaseOne` -> `PhaseTwo` at 50% HP) with a `LeapSlam` phase-transition interrupt.
- **`Boss.prefab`** (`BossCombat.asset`): All `Elite` verbs plus `SlamBarrageBehaviour`, `BeamAttackBehaviour`, and `WarpBehaviour`; 3-phase `CombatPhaseProfile` (`PhaseOne` -> `PhaseTwo` at 66% -> `PhaseThree` at 33%) with a `SlamBarrage` phase-transition interrupt; gated by `BossEncounterActivator` until the encounter room is unlocked.

## Rebuilding Graphs and Wiring Prefabs

In the Unity Editor or batch mode:

- **Rebuild Blackboard, Subgraphs, and Entity Graphs**: `Tools/AI/Rebuild All AI Graphs` (`AIGraphBuilder.BuildAllFromBatch`).
- **Rewire Enemy, Elite, and Boss Prefabs**: `Tools/AI/Wire All AI Prefabs` (`AIPrefabWirer.WireAllFromBatch`).
