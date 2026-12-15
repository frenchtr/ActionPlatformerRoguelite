# Action runtime

Execution plan for one cast clock. Weapon attacks, the signature ability, and enemy attacks share that clock. Dash, jump, and backstep stay movement modules.

Read this with [`core-gameplay-loop.md`](./core-gameplay-loop.md) and [`boss-ai.md`](./boss-ai.md). This plan replaces the ability executor, the enemy attack timeline, and the weapon hold, draw, and heavy-restore path. It does that one attack at a time.

## Outcome

A sword tap, a sword hold, a bow loose, Rolling Thunder, and one enemy attack each run as an `ActionInstance`. Starting one copies prefab fields into that instance. Heavy selects another profile for the copy. A relic adds modifiers on top. The prefab components stay as authored.

Entering Active emits a hit. The hit carries a channel. Weapon hits keep riposte, backstab, and weapon boons. Ability hits keep ability boons. Both then call `Health.TakeDamage`.

## Decisions

| Topic | Choice |
|---|---|
| Phases | Idle, Ready, Windup, Active, Recovery. Keep these until a real action cannot be expressed. |
| What shares the clock | Player weapon casts, signature casts after their cost gate, enemy attacks. |
| What stays out | Dash, jump, backstep, grapple. A behavior tactic only starts a cast. |
| Authoring | Prefab fields are the base numbers. No action ScriptableObject in this plan. |
| Mutation | Copy at start. `HeavySwing` is an alternate profile, not a delta and not a write onto the light components. Relics are modifiers applied to the copy. A relic taken mid-swing applies on the next start. |
| Sync | Editor phase bar. It samples the existing Mecanim clip, draws the hitbox, and shows audio and VFX marks. Timeline stays off combat. |
| Migration | Strangler. An attack moves when its milestone lands. Neighbors keep their current clock. |
| Hit calls outside this clock | Dash contact, condition ticks, and unmigrated attacks keep their current `TakeDamage` paths. |

## Shape

New code lives in `Assets/Runtime/Action/`. Editor code lives in `Assets/Runtime/Action/Editor/` with `TravisRFrench.ActionPlatformerRoguelite.Editor.asmref`. Edit Mode tests live in `Assets/Runtime/Action/Tests/EditMode/` with `TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.asmref`.

| Type | Responsibility |
|---|---|
| `ActionPhase` | Idle, Ready, Windup, Active, Recovery. |
| `ActionChannel` | Weapon, Ability, Enemy. The hit boundary uses this to pick riposte, backstab, and which boon path runs. |
| `ActionSnapshot` | Copied durations, damage, hitbox, reach, and delivery kind. Immutable after the start. |
| `ActionModifier` | A named delta applied when effective values are read. Does not write the snapshot. |
| `ActionInstance` | Phase, time remaining, snapshot, modifiers. `Begin`, `Tick`, `Cancel`. Exposes time-until-impact and follow-through in the same sense as `WeaponSwingClock`. |
| `IActionSource` | One adapter per migrated attack. Reads that attack's prefab fields into a snapshot. |

`ActionInstance` does not search the scene, play animation, or call `Physics`. The starter ticks it. A delivery adapter, owned by the starter, runs on the Active boundary and calls the existing resolver and damage effect for that attack.

Starters:

- Weapon gesture, in `WeaponModule`. Tap or hold. No resource gate. Bow raise stays here.
- Ability button, in `AbilityCasterModule`. Cooldown, cost, sealed, and suppressed stay in front of `Begin`. A failed gate does not create a running instance.
- Behavior tactic. The existing execute-verb node still calls `TryBegin`. The migrated verb builds an instance inside `TryBegin`.

`CharacterAnimator` keeps reading time-until-impact and follow-through. `WeaponModule.TryCopySwingTiming` returns the instance's values when a weapon cast is running.

## Strangler rule

Each milestone switches one attack. `WeaponModule` branches on the equipped weapon: a moved weapon uses `ActionInstance`, a weapon that has not moved still ticks `Ability`. On an enemy, only the migrated verb stops using `AttackTimeline`. The other verbs on that prefab keep it.

Do not delete `Ability`, `AttackTimeline`, or `TelegraphAttackScheduler` in this plan. Pulse, Arc, melee slash, leap slam, beam, barrage, and warp still need them.

## Milestone 1 — Greatsword light

`WeaponModule` starts an instance from the light swing fields on tap. It does not tick `Ability` for that swing. Windup, Active, and Recovery use today's durations. Active resolves through the existing `ForwardBoxResolver` and `SwingDamageEffect`, including hit-once for the window. Cancel during Windup returns to Idle and does not hit.

`TryCopySwingTiming` reads the instance. `IsAttacking` is true during Active.

The phase bar scrubs this swing. It reads the light durations, samples the attack clip on `WeaponAnimationSet`, draws the `ForwardBoxResolver` volume, and marks the existing swing audio and impact shake. Dragging a phase edge writes the same serialized duration the instance will copy.

### Touch

- Add `Assets/Runtime/Action/` types above, with a sword source that reads `TimedWindup`, `ActiveWindowDelivery`, `TimedRecovery`, `ForwardBoxResolver`, and `SwingDamageEffect`.
- `Assets/Runtime/Weapon/WeaponModule.cs` — light path only. Bow and heavy still use the current code.
- `Assets/Runtime/Action/Editor/ActionPhaseBar.cs` — sword light preview.

### Tests

- New `ActionInstanceTests`: Idle to Windup to Active to Recovery to Idle. Cancel in Windup emits no hit boundary. Active boundary fires. Snapshot fields stay unchanged after tick.
- Existing `WeaponModuleTests`, `WeaponCastCancelTests`, and `PlayerWeaponPrefabSwingTests` cover the moved light swing.
- `WeaponHeavyAttackTests` and `BowWeaponTests` still pass on the old path.

### Done

Light attack, cancel, and animator timing match the current sword tests. Heavy and bow are unchanged.

## Milestone 2 — Greatsword heavy

A completed hold starts an instance whose snapshot is the `HeavySwing` profile. Releasing before `WeaponModule.DefaultHeavyHoldSeconds` starts the light snapshot. `Ready` is the hold. Nothing copies light durations onto the live components and restores them afterward.

The phase bar previews the heavy profile from the same window.

### Touch

- `WeaponModule.ConsiderAttack`, `BeginHeavy`, `RestoreLightSwing`.
- Sword source grows a heavy snapshot read from `HeavySwing`.

### Tests

- A heavy start leaves `TimedWindup`, `ActiveWindowDelivery`, `TimedRecovery`, and `ForwardBoxResolver` at their light values after Recovery.
- Existing `WeaponHeavyAttackTests`.

### Done

Heavy timing and damage match today, and the light components are unchanged when the heavy swing ends.

## Milestone 3 — One sword relic

Move windup reduction. `ReduceAttackWindupEffect` already calls `IWeaponLoadout.ReduceWindupDuration`. For a sword on the new clock, that method records an `ActionModifier` the next sword snapshot includes. It does not call `TimedWindup.SetDuration`.

Reach stays on `AddForwardReach` until the bow milestone needs the same pattern. One relic is enough to prove the modifier. Windup is the one, because it is visible on the phase bar.

### Touch

- `WeaponModule.ReduceWindupDuration`.
- Sword source applies recorded modifiers when it builds a snapshot.
- `Assets/Runtime/Effects/ReduceAttackWindupEffect.cs` stays a caller of `IWeaponLoadout`. The effect class does not learn about `ActionInstance`.

### Tests

- Recording a windup reduction changes the next instance's effective windup.
- Clearing it, the path `WeaponModule.Reset` already owns, makes the following instance use the prefab duration.
- The prefab component's serialized duration is unchanged in both cases.
- Existing `ScalarUpgradeEffectTests` and weapon module tests.

### Done

Taking the windup relic shortens the next sword swing. Removing it restores the prefab duration. The current swing, if one is running, keeps the duration it copied.

## Milestone 4 — Bow

Draw is `Ready`. It ends on attack release, or on cancel. Loose is Active and spawns the current arrow from the copied `BowShot` numbers. Recovery follows. Raise, arrow-loaded, and the draw pose stay on `WeaponModule`. They are not phases.

The phase bar scrubs the loose. Draw preview keeps the charge pose already driven by `ChargeOnHoldTrigger`.

### Touch

- Bow source reads draw time, damage fraction, speeds, lifetime, and arrow size from the bow components.
- `WeaponModule` bow branch: `StartDraw`, `Loose`, and draw cancel create and tick an instance. `Ability` no longer times the loose.
- `ChargeOnHoldTrigger` can remain the place draw charge accumulates. The instance's Ready exit is the button release, which today calls `Release`.

### Tests

- `BowWeaponTests`: tap looses a short shot, hold looses a charged shot, cancel during draw fires nothing.
- A bow start does not change the serialized shot fields.

### Done

Those three bow cases pass, and the sword milestones still pass.

## Milestone 5 — Rolling Thunder

The ability gate stays in `AbilityCasterModule` and on the ability's cost and cooldown components. A passed gate starts an instance from the Rolling Thunder prefab. Active keeps `RollingThunderDelivery`: segment interval, max live segments, max segments, and the blocker stop. Each segment is a hit boundary with channel Ability. Recovery begins when the delivery completes. `Ability.Tick` does not advance this prefab.

Pulse and Arc keep the ability executor.

### Touch

- Thunder source reads cost, cooldown, and `RollingThunderDelivery` fields.
- `AbilityCasterModule` starts the instance for the Rolling Thunder id (`SignatureAbilityIds.RollingThunder`) and ticks it.
- `RollingThunderDelivery` stays the segment spawner. It is driven by the Active boundary instead of `Ability`'s firing state.

### Tests

- Cost and cooldown still refuse a start.
- Segment count, interval, and blocker stop match `RollingThunderDeliveryTests`.
- A sword swing and a thunder cast can be described by two instances. This milestone does not require both to run on one frame in play mode. The player has one of each equipped. The test is that thunder's instance does not depend on `AbilityState`.

### Done

Rolling Thunder's cost, cooldown, segments, and blocker behavior match the current tests. Pulse and Arc still tick through `Ability`.

## Milestone 6 — One enemy verb

Choose while implementing, after reading `ChargeAttackBehaviour` and `GroundSlamBehaviour`. Port the one whose start is a telegraph, one damage volume, and no landing wait or combo chain. Leave the other on `AttackTimeline`.

The tactic and `ExecuteVerbActionBase` stay. `TryBegin` on the chosen verb copies its serialized durations, damage, and hitbox into an instance and ticks that instead of `TelegraphAttackScheduler`. Windup drives the existing indicator. The pre-impact defense window is the tail of Windup, using the verb's current `preImpactDefenseWindow`. Active applies damage through `HitboxUtility` with channel Enemy, and runs the motion that verb already has. Parry cancel still stops the cast before the hit.

Other verbs on the same prefab keep `AttackTimeline`.

### Touch

- Enemy source for the chosen behaviour.
- That behaviour's `Begin` and tick. Shared code on `AICombatBehaviourBase` grows a path the chosen verb uses. Unmigrated verbs keep the scheduler.
- Phase bar is optional here. The enemy indicator is the sync view. Do not block the milestone on a second scrubber.

### Tests

- The chosen verb's existing timeline tests, retargeted at the instance: telegraph length, active hit, cancel, defense window.
- A sibling verb on the elite or boss still reports `TelegraphAttackScheduler` busy while it runs.

### Done

The chosen verb matches its current telegraph, hit, and cancel tests. Melee slash still runs on `AttackTimeline`.

## Test gate

Every milestone adds Edit Mode tests for the new instance behavior and updates the existing tests of the attack it moves. Run those Edit Mode tests, plus the previous milestones' tests, before calling the milestone done. Play Mode tests for that attack run when the Edit Mode tests are not enough to see the animator, the arrow, or the indicator.

Implementation commits and test commits stay separate, per `.cursor/skills/create-branches-and-prs/SKILL.md`.

## Out of scope

- Pulse, Arc, melee slash, leap slam, beam, barrage, warp, and dash contact.
- Deleting `Ability`, `AttackTimeline`, or `TelegraphAttackScheduler`.
- An action ScriptableObject, a custom timeline editor, or a Timeline mirror of the sword.
- Folding dash, jump, or backstep into `ActionInstance`.
- Rewriting `Health`, `BoonRuleState`, the behavior graph, or movement modules.
- Multiplayer.

## Risks

| Risk | Response |
|---|---|
| `WeaponModule` still owns bow state and sword input in one type. | Branch inside it per milestone. Split the gesture into its own type only when the bow milestone makes the branch hard to follow. |
| Animator drift. | `TryCopySwingTiming` is the contract. Milestone 1 does not change `CharacterAnimator` unless that method cannot express the instance. |
| Two clocks on one weapon prefab. | A moved weapon does not tick `Ability` for the swing. The components remain so the source can read them. |
| Enemy base class serves seven verbs. | The instance path is opt-in on the chosen verb. The scheduler remains the default. |
| Relic effects mutate loadout methods that the bow still needs. | Milestone 3 changes windup only. Reach and the other `IWeaponLoadout` writers stay on the old setter until a later attack needs them. |
