# Modular AI & Combat Architecture

All enemy entities (**Horde** enemies such as `PatrolSlashEnemy`, **Elite**, **Boss**, and future archetypes) share an 8-layer modular AI architecture built on **Unity Behavior** (`com.unity.behavior`), **Kinematic Character Controller (KCC)**, **Reactive Sensors**, **Squad Coordination**, and an open **Verb Capability Seam**.

## 8-Layer AI Taxonomy

| Layer | Responsibility | Key Components / Assets |
| --- | --- | --- |
| **1. Universal Entity Shell** | Single root graph for every AI entity: phase-transition interrupts, aggro gate, dynamic `BrainGraph` dispatch (`RunSubgraphDynamic`), recovery rest, and `IdleVerb` fallback | `Assets/Runtime/AI/Graphs/EntityShellGraph.asset` |
| **2. Co-located Entity Brains** | Optional enemy-specific overrides (phase gates, low-health pressure, signature tactics) delegating to reusable Archetypes | `Assets/Runtime/Elite/EliteBrain.asset`, `Assets/Runtime/Boss/BossBrain.asset` |
| **3. Archetype Playbooks** | Reusable `Situation -> Tactic` playbooks defining combat personality (`Aggressive`, `Defensive`, `Supportive`, `Balanced`) | `Assets/Runtime/AI/Graphs/Archetypes/*.asset` |
| **4. Situation Predicates** | Pure Blackboard conditions gating which Tactic runs (`DistanceInRangeCondition`, `FloatAtMostCondition`, `VariableComparisonCondition`) | `Assets/Runtime/AI/Behavior/DistanceInRangeCondition.cs`, `FloatAtMostCondition.cs` |
| **5. Goal-Oriented Tactics** | Reusable "Do X" subgraphs with **no macro entry range guard**; compose movement and `ExecuteVerbAction` fallbacks | `Assets/Runtime/AI/Graphs/Tactics/*.asset` |
| **6. Open Verb Capability Seam** | Open `AIVerbTag` ScriptableObjects + `IAIVerb` interface + O(1) `AIVerbRegistry`, bridging both `AICombatBehaviourBase`/`PatrolBehaviour` and player-style `Runtime.Ability.Ability` via `AbilityVerbAdapter` | `AIVerbTag`, `IAIVerb`, `AIVerbRegistry`, `AbilityVerbAdapter`, `ExecuteVerbAction`, `NotLastExecutedVerbCondition`, `Assets/Runtime/AI/Verbs/*.asset` |
| **7. State, Instance & Squad Plane** | Reactive world sensors, per-prefab/per-instance config overrides, and multi-enemy attack tokens / flanking slots / ally health tracking | `PlayerTargetSensor`, `ArenaBoundsSensor`, `CombatPhaseSensor`, `AIEntityInstanceConfig`, `SquadCoordinator`, `SquadMemberSensor`, `Assets/Runtime/AI/Graphs/AICombatBlackboard.asset` |
| **8. KCC Locomotion & Combat Feedback** | Physics-safe movement, gravity, wall clamping, leap arcs, teleports, telegraphs, contact damage, and hit flashes | `CharacterMovementController`, `MoveModule`, `AICommandBridge`, `AIMotionModule`, `AttackTelegraphVisual`, `AttackActiveFeedback`, `DamageHitFlash` |

## Subgraph Representation Rules

Every authored subgraph (`Tactic`, `Archetype`, and `Entity Brain`) follows the Unity Behavior **Subgraph Representation** contract so parent graphs stay readable and self-documenting in the Behavior Graph editor:

1. **Subgraph `StoryInfo`**: Each subgraph authoring asset populates `BehaviorAuthoringGraph.Story` with a human-readable sentence starting with `[Self]` and declares `StoryVariableNames = ["Self"]` + `Variables = [Self : GameObject]` backed by its exposed `Self` Blackboard variable:
   - Tactics: `"[Self] executes <Name> tactic"`
   - Archetypes: `"[Self] adopts <Name> archetype"`
   - Entity Brains: `"[Self] runs <Name> brain"`
2. **Parent `SubgraphNodeModel` rendering**: Every static `SubgraphNodeModel` in a parent graph sets `ShowStaticSubgraphRepresentation = true`, refreshes `EnsureFieldValuesAreUpToDate()` so `m_StoryFields` populate cleanly, and links `Self` plus all exposed `AICombatBlackboard` variables.
3. **Dynamic root dispatch**: `EntityShellGraph` uses a dynamic `SubgraphNodeModel` (`IsDynamic = true`, `SubgraphField` bound to `BrainGraph`, `BlackboardAssetField = AICombatBlackboard`) with all shared Blackboard variables overridden for bidirectional sync. Horde enemies point `BrainGraph` directly at an Archetype (skipping the Entity Brain layer); Elites and Bosses point `BrainGraph` at their co-located Brain asset.

## Open Verb Seam & Ability Adapter

Possessing a verb is strictly possessing an enabled `IAIVerb` component on the entity (or child GameObject) registered under a canonical `AIVerbTag` asset (`Assets/Runtime/AI/Verbs/`):

- **`AIVerbTag`**: ScriptableObject identifying an open verb slot (`Id`, `DisplayName`, `DefaultTelegraphColor`). Canonical verbs: `PatrolVerb`, `MeleeSlashVerb`, `ChargeAttackVerb`, `GroundSlamVerb`, `LeapSlamVerb`, `SlamBarrageVerb`, `BeamAttackVerb`, `WarpVerb`, `HealAllyVerb`, `SummonAllyVerb`, `BuffSelfVerb`, `DetonateVerb`.
- **`IAIVerb`**: Uniform contract (`VerbTag`, `FacingPolicy`, `IsRunning`, `CanActivate`, `TryBegin()`, `Cancel()`). `AICombatBehaviourBase` and `PatrolBehaviour` implement `IAIVerb` directly.
- **`AIVerbRegistry`**: Indexes `GetComponentsInChildren<IAIVerb>(true)` on `Awake()`, supports runtime `Register`/`Unregister`, and supports optional per-`CombatPhase` allowed-verb masks (`PhaseVerbMask[]`).
- **`AbilityVerbAdapter`**: `MonoBehaviour, IAIVerb` wrapping a `Runtime.Ability.Ability` component so enemies can execute player-style abilities (`CanActivate` checks `AbilityState.Idle && ability.CanActivate()`, `TryBegin()` calls `ability.TryActivate()`, `Cancel()` calls `ability.RequestStop()`, and ticks `ability.Tick(Time.deltaTime)` locally when not driven by an `AbilityCasterModule`).
- **`ExecuteVerbAction`**: Single Behavior action (`"[Self] executes [Verb]"`). Capability and affordance checks are baked into `OnStart()` via `AIVerbRegistry.TryGetAvailableVerb(...)` — if the entity lacks the verb or `CanActivate` is false, it returns `Status.Failure` immediately on frame 0 so `Selector` branches fall through without graph-level capability conditions. Automatically applies `IAIVerb.FacingPolicy` (`FacePlayerTarget` or `FaceSupportTarget`), writes `LastExecutedVerb` when `RecordAsLastVerb` is enabled, and cancels cleanly in `OnEnd()`.
- **`NotLastExecutedVerbCondition`**: Prevents repeating the same `AIVerbTag` back-to-back while higher-priority alternatives are available.

## Tactics, Archetypes & Entity Brains

### Tactics (`Assets/Runtime/AI/Graphs/Tactics/`)

Tactics contain **no macro entry range guard**; Situations in Archetypes/Brains decide when to invoke them:

- **`CloseToMeleeTactic`**: Chases the player using `AssignedSlotOffset` to `MeleeAttackRange`, then executes `MeleeSlashVerb` when inside melee reach.
- **`PunishPocketTactic`**: `GroundSlamVerb` (not last) -> corner-escape `WarpVerb` (not last, `DistanceToFacingWall <= 3.5`) -> `MeleeSlashVerb` (not last) -> `MeleeSlashVerb` fallback.
- **`CloseGapTactic`**: `LeapSlamVerb` (`IsPlayerElevated`, not last) -> `ChargeAttackVerb` (`DistanceToFacingWall >= 3.0`, not last) -> `LeapSlamVerb` (not last) -> `WarpVerb` (not last).
- **`RangedPressureTactic`**: `BeamAttackVerb` (not last) -> `SlamBarrageVerb` (not last) -> `WarpVerb` (not last) -> `LeapSlamVerb` (not last).
- **`MaintainDistanceTactic`**: `WarpVerb` (not last) -> `BeamAttackVerb` (not last).
- **`HoldPerimeterTactic`**: Holds horizontal standoff offset (`AssignedSlotOffset` + standoff distance outside melee pocket) via `ChasePlayerAction`, then faces the player.
- **`SupportAlliesTactic`**: `HealAllyVerb` (not last) -> `SummonAllyVerb` (not last) -> `BuffSelfVerb` (not last).
- **`KamikazeTactic`**: Closes to tight range via `ChasePlayerAction`, then executes `DetonateVerb` -> `GroundSlamVerb` -> `LeapSlamVerb`.

### Archetypes (`Assets/Runtime/AI/Graphs/Archetypes/`)

- **`AggressiveArchetype`**: `PlayerInPocket & HasAttackToken -> PunishPocketTactic`, `PlayerInMidRange & HasAttackToken -> CloseGapTactic`, `HasAttackToken -> CloseToMeleeTactic`, fallback `HoldPerimeterTactic`.
- **`DefensiveArchetype`**: `PlayerInPocket -> MaintainDistanceTactic`, `PlayerInFarRange -> RangedPressureTactic`, fallback `MaintainDistanceTactic` -> `CloseToMeleeTactic`.
- **`SupportiveArchetype`**: `PlayerInPocket -> MaintainDistanceTactic`, `LowestAllyHealthRatio <= 0.6 -> SupportAlliesTactic`, fallback `RangedPressureTactic` -> `MaintainDistanceTactic`.
- **`BalancedArchetype`**: `SelfLowHealth -> MaintainDistanceTactic`, `PlayerInFarRange -> RangedPressureTactic`, `PlayerInPocket & HasAttackToken -> PunishPocketTactic`, `PlayerInMidRange & HasAttackToken -> CloseGapTactic`, `HasAttackToken -> CloseToMeleeTactic`, fallback `HoldPerimeterTactic`.

### Entity Brains & Prefab Composition

All three prefabs run `EntityShellGraph.asset` and carry `AIVerbRegistry`, `AIEntityInstanceConfig`, and `SquadMemberSensor`:

- **`PatrolSlashEnemy.prefab`**: `BrainGraph = AggressiveArchetype` (skips Entity Brain), `IdleVerb = PatrolVerb`, `PhaseTransitionVerb = null`; verbs: `PatrolBehaviour` (`PatrolVerb`), `MeleeSlashBehaviour` (`MeleeSlashVerb`), `ChaseBehaviour`, `ContactDamageBehaviour`, flat 1-phase `CombatPhaseProfile`.
- **`Elite.prefab`**: `BrainGraph = Assets/Runtime/Elite/EliteBrain.asset` (low-health pressure overrides falling through to `AggressiveArchetype`), `IdleVerb = null`, `PhaseTransitionVerb = LeapSlamVerb`; verbs: `MeleeSlash`, `ChargeAttack`, `GroundSlam`, `LeapSlam`; 2-phase `CombatPhaseProfile` (`PhaseOne` -> `PhaseTwo` at 50% HP).
- **`Boss.prefab`**: `BrainGraph = Assets/Runtime/Boss/BossBrain.asset` (`PhaseThree` mid-range `RangedPressureTactic` + far-range `RangedPressureTactic` falling through to `AggressiveArchetype`), `IdleVerb = null`, `PhaseTransitionVerb = SlamBarrageVerb`; verbs: all Elite verbs plus `SlamBarrage`, `BeamAttack`, and `Warp`; 3-phase `CombatPhaseProfile` (`PhaseOne` -> `PhaseTwo` at 66% -> `PhaseThree` at 33%); gated by `BossEncounterActivator`.

## Instance Config & Squad Coordination

- **`AIEntityInstanceConfig`** (`[DefaultExecutionOrder(-60)]`): Holds per-prefab / per-instance overrides (`BrainGraph`, `PhaseTransitionVerb`, `IdleVerb`, `AggroDetectionRange`, `MeleeAttackRange`, `LongAttackRange`, `LowHealthThreshold`, `RecoveryRestDuration`) and pushes them into `BehaviorGraphAgent` on `Awake`/`OnEnable`/`Start` or dynamically via `ApplyOverrides(...)`.
- **`SquadCoordinator`** (`[DefaultExecutionOrder(-55)]`) & **`SquadMemberSensor`** (`[DefaultExecutionOrder(-50)]`):
  - Grants up to `maxSimultaneousAttackers` melee attack tokens (`HasAttackToken`) sorted by proximity to the player.
  - Assigns alternating left/right horizontal slot offsets (`AssignedSlotOffset = ±ring * slotSpacing`) so swarm enemies flank and hold perimeter instead of stacking KCC capsules.
  - Computes `LivingAllyCount`, `LowestAllyHealthRatio`, and `SupportTarget` for supportive archetypes.
  - When solo (no coordinator attached), `SquadMemberSensor` writes safe solo defaults (`HasAttackToken = true`, `AssignedSlotOffset = 0f`, `LivingAllyCount = 0`, `LowestAllyHealthRatio = 1f`, `SupportTarget = null`).
  - `RoomWaveDirector.SpawnWave(...)` automatically ensures a `SquadCoordinator` for multi-enemy waves and registers each spawned enemy's `SquadMemberSensor`.

## Rebuilding Graphs and Wiring Prefabs

In the Unity Editor or batch mode:

- **Rebuild VerbTags, Blackboard, Tactics, Archetypes, Entity Brains, and EntityShellGraph**: `Tools/AI/Rebuild All AI Graphs` (`AIGraphBuilder.BuildAllFromBatch`).
- **Rewire PatrolSlashEnemy, Elite, and Boss Prefabs**: `Tools/AI/Wire All AI Prefabs` (`AIPrefabWirer.WireAllFromBatch`).
