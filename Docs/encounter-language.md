# Encounter language

Horde composition uses two contexts. They do not reference each other.

The **room** is a place. It offers spawn points and nothing about who appears.

**Budgeting** is the fight's composition. It owns pools, plans, and the live encounter. It references an encounter plan. It accepts a slot count as a plain number. It has no room, no pose, and no prefab.

The **edge** is the only composition between them. The run supplies a plan id when a fight starts. The edge reads the room's layout, computes the slot count, asks budgeting for a roster, places that roster, shows the telegraph, and spawns the bodies.

## Terms

| Term | Context | Meaning |
| --- | --- | --- |
| Spawn layout | Room | The places one room offers. |
| Spawn point | Room | One place. An id and a pose. |
| Enemy kind | Budgeting | A catalog entry. A cost, and the id of the body to spawn. |
| Cost | Budgeting | What a kind spends from a budget. The basic body costs 1. |
| Enemy pool | Budgeting | The set of kinds an encounter may buy. Membership is the mix. |
| Budget | Budgeting | What one wave may spend. |
| Encounter plan | Budgeting | Shared asset. One pool, an ordered list of wave plans, and whether that list loops. |
| Wave plan | Budgeting | The budget for one beat. |
| Encounter | Budgeting | The live fight. Its waves, the roster it has committed, and whether it is cleared. |
| Wave | Budgeting | One beat. One roster. It stays open until every body from that roster is defeated. |
| Roster | Budgeting | The kinds a wave bought. No points. |
| Roster factory | Budgeting | Builds a roster from a pool, a budget, a slot count, and a seed. |
| Max slots | Edge | How many bodies this wave may place. Passed into budgeting as an integer. |
| Assignment | Edge | One kind id paired with one spawn point id. |
| Placer | Edge | Pairs a roster with distinct spawn points. One body per point. |
| Telegraph | Edge | The warning before a roster appears. |
| Combatant spawner | Edge | Turns an assignment into a body. |

A wave is only that beat. The layout is the places. The pool is who may be bought. The roster is who was bought. An assignment is who stands where. Spawning is creating the body.

## Rules

- A room does not reference a plan, a pool, a budget, or a wave.
- Budgeting does not reference a room. The run passes a plan id in. The room id is used only to find the layout.
- An encounter plan names one pool. Every wave in that plan buys from it.
- A wave plan is a budget. It has no delay, no count, and no list of kinds.
- Kinds have cost. They have no weight. A pick is uniform among kinds that still fit the remaining budget, the remaining slots, and the pool.
- The factory stops when nothing left fits. Unspent budget is dropped.
- The roster's cost is at most the wave's budget. Its size is at most the slot count.
- Max slots is 60% of the room's spawn points, and at least one when the room has a point. That rule lives on the edge. A point does not store it.
- The next wave commits only after every body from the current roster is defeated.
- The telegraph wait is `WarningSeconds` (2.5) for every wave in every fight, including the opening wave and the first wave of a loop. Marker stagger is part of the telegraph. Budgeting does not own the clock. Bodies become the wave's alive count when the warning ends and they are released.
- One wave releases once.

## Current names

Use the term in new work. The current types stay until budgeting replaces them.

| Current name | Term |
| --- | --- |
| `EnemySpawnPoint`, `WaveSpawnPoints` | Spawn point, spawn layout |
| `WaveSpawnLayout` | Placer, plus the max-slots rule |
| `WaveDefinition.Count` | Wave plan budget. Cost 1 keeps a budget of 3, 5, or 7 equal to today's counts |
| `WaveDefinition.DelayBeforeSpawn` | Telegraph |
| `enemyPrefab` on the director | An enemy kind in an enemy pool |
| `waves`, `endlessMode`, `TeachingWaveConfig` | Encounter plan |
| `WaveEncounterState` | Encounter |
| `WaveScript` | Roster factory, placer, and combatant spawner |
| `RoomWaveDirector` | Edge host. It keeps arming and the clear signal. It does not own the plan |

## Names that stay

These keep their names until their own contexts are redone. None of them is the encounter aggregate.

| Name | What it is |
| --- | --- |
| Encounter session, encounter script, dormant encounter | Arming and publishing clear |
| Encounter chain, chain entry | The run's sequence of rooms |
| Encounter stat scaler, run threat | Stat multipliers |
| Elite encounter, boss encounter | Other fights |

`Assets/Runtime/Rooms/` stays the shell. `Assets/Runtime/Room/` is the current horde edge and the telegraph. Budgeting types get their own feature folder when they exist.
