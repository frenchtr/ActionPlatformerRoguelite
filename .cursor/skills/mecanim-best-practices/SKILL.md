---
name: mecanim-best-practices
description: >-
  Mecanim best practices from Unite 2016 "Mecanim Bonsai" (Will Armstrong,
  Firewatch and ReCore), applied to this project's generated Animator. Use
  when creating or editing an Animator Controller, layer, blend tree,
  transition, parameter, avatar mask, AnimatorOverrideController, animation
  event, or StateMachineBehaviour, and when changing CharacterAnimator,
  CharacterAnimationPose, or PlayerAnimatorBuilder.
---

# Mecanim best practices

Mecanim is a visual scripting language for animation. Build an Animator Controller the way you build a script: clear, reusable, extendable, and debuggable. An untended graph becomes a web of states. Trim it as the game grows.

Source: Will Armstrong, [Unite 2016 — Mecanim Bonsai: Lessons from Firewatch and ReCore](https://www.youtube.com/watch?v=8VgQ5PpTqjc). The patterns below are that talk, mapped onto the controller this project already ships.

## Source of truth

`PlayerCharacter.controller` is generated. Edit the builder and the pose math, then rebuild. A hand edit of the `.controller` disappears on the next build.

| Piece | File |
| --- | --- |
| Parameter names, layer names | `Assets/Runtime/Domain/PlayerCharacter/CharacterAnimationPose.cs` (`CharacterAnimationParameters`) |
| Speeds, blend times, weight snap, swing timing | `CharacterAnimationPose` in the same file |
| Who writes parameters and layer weights | `Assets/Runtime/Domain/PlayerCharacter/CharacterAnimator.cs` |
| Graph, mask, transitions | `Assets/Runtime/Domain/PlayerCharacter/Editor/PlayerAnimatorBuilder.cs` |
| Per-character clip swaps | `Assets/Runtime/Domain/PlayerCharacter/Editor/CharacterPresentationBuilder.cs` |
| Graph contract | `Assets/Runtime/Domain/PlayerCharacter/Tests/EditMode/PlayerAnimatorGraphTests.cs` |

Rebuild with **Tools/Player/Build Mecanim Animator**. That menu also rewires the player, horde, elite, and boss prefabs.

The motor owns velocity. `applyRootMotion` stays off. The dash pose is the in-place clip, and dash travel comes from the sampled horizontal curve on `DashModule`. Locomotion, jump, and backstep stay on the motor.

## The graph already here

Three layers. Each layer has one job.

| Layer | Weight | Blend | Job |
| --- | --- | --- | --- |
| `Base` | 1 | Override | Locomotion and airborne blend trees, plus Dash, Backstep, and MoveSwing |
| `Upper Body` | 0 until a swing or block | Override, avatar mask | Empty hub, Swing, Block. Mask is body, head, arms, fingers. Legs stay on Base |
| `Death` | 0 until dead | Override | One Death state. Upper-body weight is forced to 0 while dead |

Base transitions are explicit, `hasExitTime` false, fixed duration, `TransitionInterruptionSource.Destination`, `orderedInterruption` true. There are no triggers and no Any State transitions. `PlayerAnimatorGraphTests` locks that.

Horde, elite, and boss use `AnimatorOverrideController` assets on the shared controller. They replace the swing clips. They do not grow a second graph.

`Animator.Play` restarts the swing clip the character is already in. It is not a way to jump to a new state.

## Where a new action goes

| Need | Put it |
| --- | --- |
| A pose that follows a float (speed, vertical speed) | A 1D blend tree with manual thresholds |
| A short masked action that starts and returns | A spoke on the Upper Body `Empty` hub |
| A full-body move with a section that must finish, then a section new input can cancel | A sub-state machine: critical state, then settle. Only settle leaves |
| The same states, different clips, on another body | An `AnimatorOverrideController` on the shared controller |
| Many variants that share one shape (items, traversal moves) | One int, transitions in ascending order, one sub-state per value |
| Breath, look offset, finger fixups that should survive state changes | An additive layer after every layer it corrects |
| Damage, hit pause, ability phase | The module that already owns that rule. The graph only reflects a bool or float |

Keep a bool for the actions this controller already has (dash, backstep, swing, block, death). Move a family to one int when the variants share a shape and a bool-per-clip would multiply parameters. Firewatch started with a parameter per item and collapsed forty item types into `ItemType`.

## Patterns

### Hide stateless complexity in blend trees

A blend tree has no state and does not call back into gameplay. It crossfades clips from parameters. Iterate inside it without breaking the rest of the game.

A web of clips that interrupt each other, with no gameplay callback, is a blend tree that has not been collapsed yet. Firewatch's map raise/idle/lower cycled every state into every other state and was a steady bug source. Driving the float from code, and slowing the rate of that write, produces a slow graceful blend without a transition-of-transitions.

Duplicate one clip at two manual thresholds to hold it across a band, then crossfade. `useAutomaticThresholds` stays false. The grounded tree holds Idle at `0` and again at `SpeedDeadzone`. Walk clips, when the clip set has them, sit between that hold and Run. Each gait threshold is the clip's authored horizontal speed, or the fallback in `CharacterAnimationPose` when the clip has none. The airborne tree holds Fall from `FallSpeed` to `FallPoseSpeed`, then Jump from `JumpPoseSpeed` to `JumpSpeed`.

### A layer is a class

Everything on a layer shares one logical job and one behavioral job. The layer decides what it overrides, which bones it touches, and whether it is override or additive. A layer that mixes locomotion, items, and hit react becomes impossible to mask.

Order layers on purpose:

1. Base locomotion.
2. Action override layers, one job each.
3. Additive polish last. An additive layer affects every layer below it. A spine breath authored into every clip hitches when those clips change. One late additive layer keeps the breath through pickups and locomotion.
4. Death as the last full-body override, with the upper body weight at 0 so the corpse is one pose.

A layer at weight `0` is not evaluated. Give every action layer `defaultWeight = 0` and raise it from `CharacterAnimator` for the frames it should win.

### Hub and spoke

The Upper Body `Empty` state is the hub. Spokes leave it and come back. A new masked action gets a spoke, a bool, and transitions both ways. Reset anything the spoke touched before returning to `Empty`.

Debugging is "which spoke is out." A cycle around the hub is the map-layer bug.

### Shared entry and shared exit

Use a sub-state machine when one action has internal variants (fast and slow vault, several put-down endings) and the parent graph should not know about them.

- Entry absorbs every inbound variation.
- The inside has one direction of flow. No cycles, no way to get stuck.
- Exit is the only way out, and it leaves cleanly.

Parent bugs live on the transition into the sub-state. Variant bugs live on the transition inside it. A new variant is a copy of that shape plus one new int value, which is how Firewatch's animator added a whole layer without a programmer.

### Critical section, then settle

Player-driven moves split in two.

- **Critical:** state changes, damage, and contact that must finish. New input does not interrupt it.
- **Settle:** the return toward idle. New input may interrupt it.

A vault that can be cancelled mid-air, or a shot that can fire again during the recover, is this split. Put both states in the sub-state. Only the settle state has a transition out.

Own the uninterruptible window in the module (dash duration, swing approach and recovery), and reflect it with a bool. This controller's transitions have no exit time, so the graph follows the bool the frame the module drops it. An exit time on a single state is what kept Firewatch playing a full fall loop after the character had already landed.

### One int, ordered transitions

When a family of clips shares a shape, key every transition off one int and order the transitions ascending (`0`, then `1`, then `2`). The int is the index of the spoke. The discipline is keeping the order; the payoff is one parameter instead of a parameter per clip. Firewatch did this for items and for traversal moves ("cool guy moves"): the volume in the world stored the int.

## Writing parameters

`CharacterAnimator.LateUpdate` is the only writer. Add a constant to `CharacterAnimationParameters`, map it in `CharacterAnimationPose.Map`, and `SetFloat` / `SetBool` it from `Write`. Gameplay reads modules and `ICharacterActionPose`. It does not read Animator state to decide rules.

### Snap weights to exactly 0 and 1

Mecanim skips a layer or a blend child at weight `0`. It still evaluates a weight of `0.001`. A stick sitting in a deadzone keeps every blend child alive.

`CharacterAnimationPose.WeightSnap` (`0.001`) and `SpeedDeadzone` (`0.01`) are the snap points. `DampGroundedWeight` already snaps to `0` and `1`. Any new weight uses the same snap. Clamp a parameter below the snap to `0` before `SetFloat`.

### Interrupts

Set `interruptionSource` to `TransitionInterruptionSource.Destination` (the Animator window calls this Next State) and `orderedInterruption` true, with `hasExitTime` false and a fixed duration. `PlayerAnimatorBuilder.AddTransition` already does this. A new transition goes through that helper.

Destination interruption lets a landing cancel an in-flight walk-to-fall blend instead of finishing the fall cycle. If a transition feels late, check its interruption source and its duration before adding states.

### Triggers

A character controller does not use triggers.

- Any transition that listens for a trigger consumes it. A later edit on another layer can clear a trigger a different layer was waiting on, and the old path just stops working.
- A trigger stays set until some transition consumes it. A press during a vault fires when the vault ends, long after the player has forgotten the press.

Bools and floats turn off when the module turns them off. A door or a one-state UI widget may use a trigger. `PlayerAnimatorGraphTests` fails if this controller grows one.

### Animation events

An event fires only if the clip is still playing at that time, on a layer whose weight is above `0`. Leaving the state early skips it. A zero-weight layer skips all of its events.

Cosmetic events (`FootL`, `FootR`) are fine. `FootstepEvents` lives on the Animator object and drops the extra step a blend tree emits when two neighbors cross a contact in the same beat.

Hits, drops, and ability phases stay in the weapon and ability modules. `SwingPlayback` stretches the clip so the strike frame meets the impact, then plays the tail at authored speed. That timing does not depend on the event surviving the transition.

If a cosmetic event must fire even when the clip is interrupted, add a `StateMachineBehaviour` that sends a message when the state exits or when normalized time passes the mark. Do that instead of hoping the clip event runs.

### State machine behaviours

An SMB is a callback on a state (`OnStateEnter`, `OnStateExit`, and the state-machine equivalents). Use one to attach animator-shaped behavior: a guaranteed event, a breakpoint.

`OnStateEnter` → `Debug.Break()` is the breakpoint for this visual script. Drop it on the state you are chasing.

Keep gameplay code out of an SMB. A rule buried on a state, on a layer, inside a controller, is a rule nobody can find. If an SMB must poke the game, it calls a method on a component on the Animator object. The module stays the authority.

This project has no SMB today. Prefer `CharacterAnimator` and the modules until the callback truly belongs to the state.

### Play, CrossFade, and a second state machine

ReCore's corebots had an AI state machine and a Mecanim graph that had to stay identical, with transitions drawn out and none drawn in. That is the point to stop adding transitions. `Animator.CrossFade` (or `CrossFadeInFixedTime`) plays the clip from code.

This project is the other case. Enemies raise the same bools through `ICharacterActionPose` and ride the shared controller. Add the action to that graph once.

`Animator.Play` stays the swing-restart path: same state, normalized time `0`. Do not add Any State transitions to reach a clip. There are none on this controller.

Sequenced non-character animation lives in `Assets/Runtime/Infrastructure/TimelineAnimation`. A cinematic or a UI tween does not grow `PlayerCharacter.controller`.

### Override controllers

One graph, many bodies. `CharacterPresentationBuilder` builds `MeleeEnemy`, `Elite`, and `Boss` override controllers that swap attack clips and keep every other clip.

Assign the override on the prefab, before the character is shown. The first `runtimeAnimatorController` assignment drops current Animator state and can hitch. Spawning with the override already set avoids that.

Do not build a sync layer for an enemy variant. Sync layers (ReCore's aim and hip-fire) copy every state and every transition so three layers stay identical except for clips. That tool is for one body with several full copies of the same locomotion. A different body with a few different clips is an override.

## Performance

When an Animator shows up in the profiler:

- A temp-allocator palette overflow means the controller has more clips than the fast allocator can hold, and Mecanim has fallen back to the general allocator. Fewer simultaneous clips is the fix.
- The usual blend cost is children whose weight is almost zero. Snap those weights to `0`.

## While you change it

- Add the parameter constant, the pose mapping, the builder transition, and the graph test in the same change.
- Assert the new transition uses `Destination` interruption and `hasExitTime` false. Assert the controller still has no trigger and no Any State transition.
- Delete a layer when its feature is cut. Firewatch shipped a direction layer that played nothing.
- A purely visual tangle can stay until it starts driving rules. The lockbox graph called into UI from animation events, so nobody could clean it without breaking the game. That is the state to avoid.
- Copy an existing pattern when someone else will add the next variant. A new spoke that reuses the hub, the mask, and the parameter names is a change an animator can make from the builder's shape.

## Checklist

```
Mecanim change:
- [ ] Controller stays generated from PlayerAnimatorBuilder
- [ ] New parameter is a constant on CharacterAnimationParameters
- [ ] Pose math snaps inactive weights to 0
- [ ] CharacterAnimator is the only parameter writer; dash travel is the sampled curve on DashModule, applied by the motor
- [ ] Layer has one job, a mask if it is partial, default weight 0 if it is an action
- [ ] Blend tree uses manual thresholds; duplicate a clip to hold a band
- [ ] Spoke returns to Empty, or sub-state leaves only through Exit
- [ ] Critical section is owned by the module; settle is the interruptible part
- [ ] No trigger, no Any State, interruption source Destination
- [ ] Variant body uses an override assigned on the prefab
- [ ] PlayerAnimatorGraphTests covers the new transition
- [ ] Tools/Player/Build Mecanim Animator regenerated the assets
```
