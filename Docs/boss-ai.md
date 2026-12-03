# Boss AI

The boss chooses its own attacks from what it senses. Every piece is split along the lines of a Unity Behavior graph, so the same logic can be driven from a graph, a blackboard, sensors and modular nodes without rewriting it.

## Pieces

| Role | Code | Behavior equivalent |
| --- | --- | --- |
| Sensor | `BossSensor` finds the player, probes arena walls, and returns a `BossSituation` | An action that fills blackboard variables (`BossSenseAction`) |
| Blackboard | `BossSituation` (distance, vertical offset, health ratio, phase index, arena bounds, corneredness) | Blackboard variables (`Distance`, `HeightOffset`, `HealthRatio`, `Phase`, `AttackKind`) |
| Decision | `BossAttackSelector` scoring `BossMoveProfile` data | A branch per move guarded by distance and phase conditions, or `BossChooseAttackAction` writing `AttackKind` |
| Behaviours | `BossController` runs steps from `BossAttackPlan` through `BossAttackScheduler` | `BossRunAttackAction` (one node, any `AttackKind`) |
| Pacing | `BossPhase` list, switched by health ratio | A switch on the `Phase` variable, `BossRestAction` for the pause |

`BossController.BeginAttack(BossAttackKind.Auto)` runs sense, choose and execute in one call. A concrete kind runs exactly that attack.

## How a move is scored

Each `BossMoveProfile` is data on the controller (`moves`):

- Hard gate: `minDistance` to `maxDistance`. Outside it the move is never chosen.
- Ideal band: `idealMinDistance` to `idealMaxDistance` is full strength and fades toward the gates.
- `minPhase` and `weightPerPhase` shift the mix as the fight escalates.
- `elevatedMultiplier` applies when the player is well above the boss. `corneredMultiplier` scales up when the player is against a wall.

Scores are squared so a clearly good move usually wins. The previous move is excluded and the one before it is halved.

Default behavior at a glance:

| Player is | Likely moves |
| --- | --- |
| Point blank | Multi slash, slash |
| Past slash range, inside charge range | Charge, slam, jump slam |
| Far across the room | Warp, beam, jump slam |
| Anywhere | Slam barrage (more often in later phases) |
| Above the boss | Less beam and charge, more barrage and slam |

## Phases

`phases` is a list ordered by descending `healthThreshold`. A phase is active once health ratio is at or below its threshold. Each phase sets `tempoScale` (telegraph and recovery), `restScale` (pause between attacks), damage, charge distance, and counts for combo swipes, barrage zones, beam sweeps, jump slams and warp follow-ups. Defaults for the boss: Opening (100%), Pressure (66%), Frenzy (33%). `PhaseChanged` fires on each change.

## Porting to a Behavior graph

Add nodes under Action/Boss and build:

```
Repeat
  Sequence
    Boss Rest
    Boss Sense            (outputs Distance, HeightOffset, HealthRatio, Phase)
    Boss Choose Attack    (writes AttackKind)
    Boss Run Attack       (AttackKind)
```

To express the decision in the graph itself, drop `Boss Choose Attack` and branch on `Distance`, `HeightOffset` and `Phase` with conditional branches, each ending in `Boss Run Attack` with a fixed kind. The controller keeps the timing, hitboxes and feedback either way.

`BossCombat.asset` currently repeats `Boss Run Attack (Auto)`, which is the shortest form of this graph. Rest and the opening delay are owned by the controller (`gapBetweenAttacks`, `initialDelay`, phase `restScale`).
