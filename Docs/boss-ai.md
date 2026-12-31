# Modular AI & Combat Architecture

All enemy entities (**Horde** enemies such as `MeleeEnemy`, **Elite**, **Boss**, and future archetypes) share an 8-layer modular AI architecture built on **Unity Behavior** (`com.unity.behavior`), **Kinematic Character Controller (KCC)**, **Reactive Sensors**, **Squad Coordination**, and a polymorphic **Verb Capability Seam**.

## 8-Layer AI Taxonomy

| Layer | Responsibility | Key Components / Assets |
| --- | --- | --- |
| **1. Universal Entity Shell** | Single root graph for every AI entity: phase-transition interrupts, stuck-jump interrupt, aggro gate, dynamic `BrainGraph` dispatch (`RunSubgraphDynamic`), recovery rest, and `IdleVerb` fallback | `Assets/Runtime/Content/Enemies/AI/Graphs/EntityShellGraph.asset` |
| **2. Co-located Entity Brains** | Optional enemy-specific overrides (phase gates, low-health pressure, signature tactics) delegating to reusable Archetypes | `Assets/Runtime/Content/Encounters/Elite/EliteBrain.asset`, `Assets/Runtime/Content/Encounters/Boss/BossBrain.asset` |
| **3. Archetype Playbooks** | Reusable `Situation -> Tactic` playbooks defining combat personality (`Aggressive`, `Defensive`, `Supportive`, `Balanced`) | `Assets/Runtime/Content/Enemies/AI/Graphs/Archetypes/*.asset` |
| **4. Situation Predicates** | Pure Blackboard conditions gating which Tactic runs (`DistanceInRangeCondition`, `FloatAtMostCondition`, `VariableComparisonCondition`, `IsStuck` + `StuckEscape`) | `Assets/Runtime/Domain/Enemies/AI/Behavior/DistanceInRangeCondition.cs`, `FloatAtMostCondition.cs`, `Assets/Runtime/Domain/Enemies/AI/StuckEscapePlanner.cs` |
| **5. Goal-Oriented Tactics** | Reusable "Do X" subgraphs with **no macro entry range guard**; compose movement and explicit verb Action fallbacks | `Assets/Runtime/Content/Enemies/AI/Graphs/Tactics/*.asset` |
| **6. Polymorphic Verb Seam** | `IAIVerb` + abstract `AIVerbBase` (`MonoBehaviour`) inherited by `AICombatBehaviourBase`, `PatrolBehaviour`, and `AbilityVerbAdapter`, driven by explicit direct-`GetComponent` Action nodes (`ExecuteVerbActionBase<TVerb>`) and Blackboard-slot `ExecuteVerbAction` | `IAIVerb`, `AIVerbBase`, `AbilityVerbAdapter`, `ExecuteVerbActionBase<TVerb>`, `ExecuteMeleeSlashAction`, `ExecuteChargeAttackAction`, `ExecuteGroundSlamAction`, `ExecuteLeapSlamAction`, `ExecuteSlamBarrageAction`, `ExecuteBeamAttackAction`, `ExecuteWarpAction`, `ExecuteVerbAction` |
| **7. State, Instance & Squad Plane** | Reactive world sensors, per-prefab/per-instance config overrides, and multi-enemy attack tokens / flanking slots / ally health tracking | `PlayerTargetSensor`, `ArenaBoundsSensor`, `StuckSensor`, `CombatPhaseSensor`, `AIEntityInstanceConfig`, `SquadCoordinator`, `SquadMemberSensor`, `Assets/Runtime/Content/Enemies/AI/Graphs/AICombatBlackboard.asset` |
| **8. KCC Locomotion & Combat Feedback** | Physics-safe movement, gravity, wall clamping, leap arcs, teleports, enemy ground jump, double jump, and wall climb (same launch speeds as the player: ground/air/wall-up `12`, wall push `10`), telegraphs, and hit flashes | `CharacterMovementController`, `MoveModule`, `JumpModule`, `AICommandBridge`, `AIMotionModule`, `AttackTelegraphVisual`, `AttackActiveFeedback`, `DamageHitFlash` |

### Attack indicators (telegraph timing)

Combat verbs telegraph through atomic typed attack indicators under `Assets/Runtime/Domain/Enemies/AI/AttackIndicators/`:

- **`DualLayerBoxAttackIndicator`** — one danger zone: translucent outer (**where**) + PrimeTween inner grow (**when**) + impact flash.
- **`AttackIndicatorOrigin`** — inner fill grows from `Left` / `Right` / `Top` / `Bottom` / `Center` (etc.) so the indicator reads where the attack is coming from.
- **Typed wrappers** — `SlashAttackIndicator`, `SlamAttackIndicator`, `ChargeAttackIndicator`, `BeamAttackIndicator`, `WarpAttackIndicator`.
- **`AttackTelegraphVisual`** — MonoBehaviour host/factory that pools those indicators; verbs acquire via `Acquire(...)` / `AcquireSlam()` etc.
- Directional verbs (slash / charge / beam) grow from the source side via facing (`FromHorizontalFacing`); AoE slam / warp use `Center`.
- Layout updates preserve grow progress so retargeting does not restart the countdown read.
- **LeapSlam** keeps the full-size landing marker through the air (`Active`) phase and flashes/hides on recovery when damage applies.
- **SlamBarrage** acquires one `SlamAttackIndicator` per zone (atomic, no shared extras list).

## Subgraph Representation Rules

Every authored subgraph (`Tactic`, `Archetype`, and `Entity Brain`) follows the Unity Behavior **Subgraph Representation** contract so parent graphs stay readable and self-documenting in the Behavior Graph editor:

1. **Subgraph `StoryInfo`**: Each subgraph authoring asset populates `BehaviorAuthoringGraph.Story` with a human-readable sentence starting with `[Self]` and declares `StoryVariableNames = ["Self"]` + `Variables = [Self : GameObject]` backed by its exposed `Self` Blackboard variable:
   - Tactics: `"[Self] executes <Name> tactic"`
   - Archetypes: `"[Self] adopts <Name> archetype"`
   - Entity Brains: `"[Self] runs <Name> brain"`
2. **Parent `SubgraphNodeModel` rendering**: Every static `SubgraphNodeModel` in a parent graph sets `ShowStaticSubgraphRepresentation = true`, refreshes `EnsureFieldValuesAreUpToDate()` so `m_StoryFields` populate cleanly, and links `Self` plus all exposed `AICombatBlackboard` variables.
3. **Dynamic root dispatch**: `EntityShellGraph` uses a dynamic `SubgraphNodeModel` (`IsDynamic = true`, `SubgraphField` bound to `BrainGraph`, `BlackboardAssetField = AICombatBlackboard`) with all shared Blackboard variables overridden for bidirectional sync. Horde enemies point `BrainGraph` directly at an Archetype (skipping the Entity Brain layer); Elites and Bosses point `BrainGraph` at their co-located Brain asset.

## Polymorphic Verb Seam & Direct `GetComponent` Actions

Possessing a verb is simply possessing an enabled `AIVerbBase` component on the entity (or child GameObject) — no tag ScriptableObjects or central registry component are required:

- **`IAIVerb` & `AIVerbBase`**: Uniform contract (`FacingPolicy`, `IsRunning`, `CanActivate`, `TryBegin()`, `Cancel()`). `AIVerbBase` is an abstract `MonoBehaviour` so Unity Behavior Blackboard variables and prefab Inspector fields can reference any verb polymorphically (`AICombatBehaviourBase`, `PatrolBehaviour`, or `AbilityVerbAdapter`).
- **`AbilityVerbAdapter`**: `AIVerbBase` subclass wrapping a `Runtime.Ability.Ability` component so enemies can execute player-style abilities (`CanActivate` checks `AbilityState.Idle && ability.CanActivate()`, `TryBegin()` calls `ability.TryActivate()`, `Cancel()` calls `ability.RequestStop()`, and ticks `ability.Tick(Time.deltaTime)` locally when not driven by an `AbilityCasterModule`).
- **Explicit Direct-`GetComponent` Actions (`ExecuteVerbActionBase<TVerb>`)**: Every standard combat verb has a thin, explicit Behavior Action node (`ExecuteMeleeSlashAction`, `ExecuteChargeAttackAction`, `ExecuteGroundSlamAction`, `ExecuteLeapSlamAction`, `ExecuteSlamBarrageAction`, `ExecuteBeamAttackAction`, `ExecuteWarpAction`) so every combat choice and fallback stays visually inspectable in the Behavior Graph debugger. `ExecuteVerbActionBase<TVerb>.OnStart()` resolves `self.GetComponentInChildren<TVerb>()`, verifies `CanActivate`, checks optional `AvoidRepeat` against `LastExecutedVerb`, applies `FacingPolicy` (`FacePlayerTarget` or `FaceSupportTarget`), calls `TryBegin()`, writes `LastExecutedVerb` when `RecordAsLastVerb` is enabled, and cancels cleanly in `OnEnd()`. If the entity lacks the component, `CanActivate` is false, or `AvoidRepeat` rejects a repeat, it returns `Status.Failure` on frame 0 so `Selector` branches fall through seamlessly.
- **Blackboard-Slot `ExecuteVerbAction`**: Polymorphic action (`"[Self] executes [Verb]"`) taking `BlackboardVariable<AIVerbBase> Verb` for prefab-assigned slots (`IdleVerb`, `PhaseTransitionVerb`, `SupportVerb`, `DetonateVerb`).

## Tactics, Archetypes & Entity Brains

### Tactics (`Assets/Runtime/Content/Enemies/AI/Graphs/Tactics/`)

Tactics contain **no macro entry range guard**; Situations in Archetypes/Brains decide when to invoke them:

- **`CloseToMeleeTactic`**: Chases the player using `AssignedSlotOffset` to `MeleeAttackRange`, then runs `ExecuteMeleeSlashAction` when inside melee reach.
- **`PunishPocketTactic`**: `ExecuteGroundSlamAction` (`AvoidRepeat`) -> corner-escape `ExecuteWarpAction` (`AvoidRepeat`, `DistanceToFacingWall <= 3.5`) -> `ExecuteMeleeSlashAction` (`AvoidRepeat`) -> `ExecuteMeleeSlashAction` fallback.
- **`CloseGapTactic`**: `ExecuteLeapSlamAction` (`IsPlayerElevated`, `AvoidRepeat`) -> `ExecuteChargeAttackAction` (`DistanceToFacingWall >= 3.0`, `AvoidRepeat`) -> `ExecuteLeapSlamAction` (`AvoidRepeat`) -> `ExecuteWarpAction` (`AvoidRepeat`).
- **`RangedPressureTactic`**: `ExecuteBeamAttackAction` (`AvoidRepeat`) -> `ExecuteSlamBarrageAction` (`AvoidRepeat`) -> `ExecuteWarpAction` (`AvoidRepeat`) -> `ExecuteLeapSlamAction` (`AvoidRepeat`).
- **`MaintainDistanceTactic`**: `ExecuteWarpAction` (`AvoidRepeat`) -> `ExecuteBeamAttackAction` (`AvoidRepeat`).
- **`HoldPerimeterTactic`**: Holds horizontal standoff offset (`AssignedSlotOffset` + standoff distance outside melee pocket) via `ChasePlayerAction`, then faces the player.
- **`SupportAlliesTactic`**: Runs `ExecuteVerbAction` on the prefab's polymorphic `SupportVerb` slot (e.g. a heal, summon, or buff `AIVerbBase` / `AbilityVerbAdapter`).
- **`KamikazeTactic`**: Closes to tight range via `ChasePlayerAction`, then runs `ExecuteVerbAction` on `DetonateVerb` -> `ExecuteGroundSlamAction` -> `ExecuteLeapSlamAction`.
- **`UnstuckTactic`**: Shell interrupt while `IsStuck` and `StuckEscape` is not `None`. Shared by horde, elite, and boss. Selector: `JumpOnto` -> `[Self] jumps onto the platform`, `JumpAcross` -> `[Self] jumps across the gap`, `JumpOver` -> `[Self] jumps over the obstacle`, `DoubleJump` -> `[Self] double jumps the obstacle`, `WallClimb` -> `[Self] wall climbs the obstacle`. A ground hop clears a rise up to `2`. A double jump clears a rise up to `4` when that arc still fits under the ceiling after the body's height. A wall climb is for a taller face that has a walkable top below the ceiling. A wall that meets the ceiling, or an arc that would hop out of the arena, stays `None`. A repeat of the same escape waits `0.5s`. The boss uses this same branch; its taller capsule is part of the ceiling check.

### Archetypes (`Assets/Runtime/Content/Enemies/AI/Graphs/Archetypes/`)

- **`AggressiveArchetype`**: `PlayerInPocket & HasAttackToken -> PunishPocketTactic`, `PlayerInMidRange & HasAttackToken -> CloseGapTactic`, `HasAttackToken -> CloseToMeleeTactic`, fallback `HoldPerimeterTactic`.
- **`DefensiveArchetype`**: `PlayerInPocket -> MaintainDistanceTactic`, `PlayerInFarRange -> RangedPressureTactic`, fallback `MaintainDistanceTactic` -> `CloseToMeleeTactic`.
- **`SupportiveArchetype`**: `PlayerInPocket -> MaintainDistanceTactic`, `LowestAllyHealthRatio <= 0.6 -> SupportAlliesTactic`, fallback `RangedPressureTactic` -> `MaintainDistanceTactic`.
- **`BalancedArchetype`**: `SelfLowHealth -> MaintainDistanceTactic`, `PlayerInFarRange -> RangedPressureTactic`, `PlayerInPocket & HasAttackToken -> PunishPocketTactic`, `PlayerInMidRange & HasAttackToken -> CloseGapTactic`, `HasAttackToken -> CloseToMeleeTactic`, fallback `HoldPerimeterTactic`.

### Entity Brains & Prefab Composition

All three prefabs run `EntityShellGraph.asset` and carry `AIEntityInstanceConfig` and `SquadMemberSensor`:

- **`MeleeEnemy.prefab`**: `BrainGraph = AggressiveArchetype` (skips Entity Brain), `IdleVerb = PatrolBehaviour`, `PhaseTransitionVerb = null`; verbs: `PatrolBehaviour`, `MeleeSlashBehaviour`, `ChaseBehaviour`, flat 1-phase `CombatPhaseProfile`. Body overlap does not deal damage.
- **`Elite.prefab`**: `BrainGraph = Assets/Runtime/Content/Encounters/Elite/EliteBrain.asset` (low-health pressure overrides falling through to `AggressiveArchetype`), `IdleVerb = null`, `PhaseTransitionVerb = LeapSlamBehaviour`; verbs: `MeleeSlashBehaviour`, `ChargeAttackBehaviour`, `GroundSlamBehaviour`, `LeapSlamBehaviour`; 2-phase `CombatPhaseProfile` (`PhaseOne` -> `PhaseTwo` at 50% HP).
- **`Boss.prefab`**: `BrainGraph = Assets/Runtime/Content/Encounters/Boss/BossBrain.asset` (`PhaseThree` mid-range `RangedPressureTactic` + far-range `RangedPressureTactic` falling through to `AggressiveArchetype`), `IdleVerb = null`, `PhaseTransitionVerb = SlamBarrageBehaviour`; verbs: all Elite verbs plus `SlamBarrageBehaviour`, `BeamAttackBehaviour`, and `WarpBehaviour`; 3-phase `CombatPhaseProfile` (`PhaseOne` -> `PhaseTwo` at 66% -> `PhaseThree` at 33%); gated by `BossEncounterActivator`.

## Player Ability states

Horde, Elite, and Boss all yield to the same Ability states. Verb rules: [`abilities.md`](./abilities.md).

- A cloaked player is hidden from enemy targeting and movement. The camera still sees the camo silhouette.
- A Grapple-suppressed enemy stops attacking and moving under its own AI until the pull and arrival hit finish.
- Skyfall knockback and stun interrupt the current enemy verb long enough for the launch or stun to read.

## Instance Config & Squad Coordination

- **`AIEntityInstanceConfig`** (`[DefaultExecutionOrder(-60)]`): Holds per-prefab / per-instance overrides (`BrainGraph`, `PhaseTransitionVerb`, `IdleVerb`, `SupportVerb`, `DetonateVerb`, `AggroDetectionRange`, `MeleeAttackRange`, `LongAttackRange`, `LowHealthThreshold`, `RecoveryRestDuration`) and pushes them into `BehaviorGraphAgent` on `Awake`/`OnEnable`/`Start` or dynamically via `ApplyOverrides(...)`.
- **`SquadCoordinator`** (`[DefaultExecutionOrder(-55)]`) & **`SquadMemberSensor`** (`[DefaultExecutionOrder(-50)]`):
  - Grants up to `maxSimultaneousAttackers` melee attack tokens (`HasAttackToken`) sorted by proximity to the player.
  - Assigns alternating left/right horizontal slot offsets (`AssignedSlotOffset = ±ring * slotSpacing`) so swarm enemies flank and hold perimeter instead of stacking KCC capsules.
  - Computes `LivingAllyCount`, `LowestAllyHealthRatio`, and `SupportTarget` for supportive archetypes.
  - When solo (no coordinator attached), `SquadMemberSensor` writes safe solo defaults (`HasAttackToken = true`, `AssignedSlotOffset = 0f`, `LivingAllyCount = 0`, `LowestAllyHealthRatio = 1f`, `SupportTarget = null`).
  - `RoomWaveDirector.SpawnWave(...)` automatically ensures a `SquadCoordinator` for multi-enemy waves and registers each spawned enemy's `SquadMemberSensor`.

## Rebuilding Graphs and Wiring Prefabs

In the Unity Editor or batch mode:

- **Rebuild Blackboard, Tactics, Archetypes, Entity Brains, and EntityShellGraph**: `Tools/AI/Rebuild All AI Graphs` (`AIGraphBuilder.BuildAllFromBatch`).
- **Rewire MeleeEnemy, Elite, and Boss Prefabs**: `Tools/AI/Wire All AI Prefabs` (`AIPrefabWirer.WireAllFromBatch`).
