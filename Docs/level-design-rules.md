# Level Design Rules

Working rules for building rooms, arenas, and traversal in this project. Use with [`core-gameplay-loop.md`](./core-gameplay-loop.md). Metrics and whitebox conventions stay current as movement and combat change; principles stay stable.

**Tone lean:** dark fairytale fantasy.  
**Camera:** side-view action platformer.  
**Room fantasy:** readable fights, expressive movement (run / jump / dash / wall-jump), Hades-like encounter structure.

### How agents use this

| Layer | Path | Role |
| --- | --- | --- |
| Doc (this file) | `Docs/level-design-rules.md` | Full source of truth — principles, metrics, process |
| Rule | `.cursor/rules/level-design.mdc` | Always-applied hard invariants (grid, material, containment) |
| Skill | `.cursor/skills/whitebox-level-room/SKILL.md` | Workflow when whiteboxing / revising a room |

Keep invariants in sync across all three. Change numbers here first, then update the rule and skill.

---

## North Stars (for spaces)

1. **Spaces serve mechanics.** Geometry exists to make run, jump, dash, wall-jump, aim, and encounter types feel good—not to look finished early.
2. **Readable density over spectacle.** Cap simultaneous complex threats; prefer waves and clear silhouettes over chaotic screen fill.
3. **Arenas lean flat first.** Add 1–2 height bands when the fight benefits. Save extreme vertical gauntlets for Traversal beats, Events, or special Bosses.
4. **Tell what, not how.** The room should make the goal obvious (clear the Combat Room, reach the exit, survive the Elite) while leaving route, timing, and improvisation open.
5. **Teach → play → challenge → surprise.** Introduce a spatial idea plainly, let the player use it, then twist it later in the run or region.
6. **Emotion starts the brief.** Pick the feeling (refuge, pressure, wonder, dread) before you mass the room; then choose shape, scale, and beats to earn it.
7. **Modular and reusable.** Prefer kit pieces and repeatable encounter shells over one-off hero geometry—especially for a roguelite room chain.
8. **Playtest early; docs lose to the pad.** Layouts and rules help you start; only Play Mode tells you if the space works.

---

## Project Whitebox Conventions

### Grid and unit scale

- Unity units are meters. Build on the Unity grid.
- Prefer geometry in **multiples of `1×1×1`**: floors, walls, ceilings, boxes, platforms, ledges, and cover proxies.
- Snap transforms to whole units unless an exception is intentional (ramps, bevels, one-off set dressing).
- Occasional exceptions are fine when a mechanic needs them (e.g. a thin gap, a ramp). Document why if the piece will be art-passed or reused.
- Keep ~90%+ of corners axis-aligned. Odd angles and organic blobs fight modular kits and side-view readability.

### Seal the corners

**Do not leave corners unbuilt.** Where a wall meets a floor or ceiling, the junction must be a solid, flush corner—not a missing `1×1` cell or stepped L-notch.

- Floor, wall, and ceiling runs share the corner cell (or an overlapping footprint that fills it). Outer enclosure silhouettes read as clean rectangles, not stepped frames.
- Typical failure: a floor strip that stops one unit short of the wall, with the wall column starting one unit above the floor (and the same gap at the ceiling). That leaves skybox showing through the corner—fix it before playtest.
- Intentional apertures (doors, gates, pits, windows) are exits or hazards, not accidental corner gaps. If a corner is open, it must be a designed aperture with a named job.
- Apply this to every enclosed shell (arenas, Shops, Events, Homes): seal every outer wall–floor and wall–ceiling corner unless the brief explicitly opens that edge.

### Materials

- When whiteboxing / greyboxing, use the **default ProBuilder URP material** only.
- Do not assign final art materials, unique colors per room, or noisy textures during blockout. Scale and silhouette come first.
- Prefer world-aligned grid / checker cues if you need distance reading; avoid flat solid colors that erase scale, and avoid busy art textures that fake polish.

### Side-view massing

- Depth (Z) is a readability rail, not a playground. Keep playable collision thin and consistent so the camera and combat stay honest.
- Ability teleports, pulls, blinks, and plunges stay on the XY play plane. See [`abilities.md`](./abilities.md).
- Floors should read as continuous bands the player can parse at a glance.
- Silhouette beats detail: a three-box room that plays well beats ornate geometry that muddies hitboxes.

### Camera must see the fight

**Do not wall off the camera view.** The side-view camera looks at the play plane; geometry must not sit between the lens and the action.

- Keep solid collision on the play plane (and thin in Z). Do not build thick foreground walls, pillars, or boxes that occlude the player, enemies, telegraphs, or pickups.
- Arena end walls and ceilings enclose the *play volume*; they must not extend toward the camera as a slab that hides the room.
- Backdrops and parallax belong *behind* the play plane (away from the camera), not in front of it.
- Temporary greybox is still bound by this: if you cannot read the silhouette in Game view, the massing is wrong—fix the shell, don’t “fix it in art.”
- When in doubt, orbit/check Game view from the gameplay camera and delete anything that steals screen space from the fight.

### Arena containment

Combat arenas (Combat Room, Elite, Boss) must keep the player inside the playable volume.

- Enclose arenas with **walls and a ceiling**—no open-top combat pits the player can jump out of.
- Wall / ceiling height (floor top → ceiling underside): **at least `4`**. Prefer **`6`** when the design and camera allow.
- `4` clears full jump apex (~`2.4`) with margin so a jump or wall-jump cannot clear the rim.
- Doors and gates are the only intentional exits; size them as apertures in the enclosure, not gaps in the ceiling line.
- Seal every wall–floor and wall–ceiling corner of the shell (see **Seal the corners**). Missing corner blocks are not exits.
- Interior lofts and platforms stay under the same ceiling; they must not create a climb-out path onto the roof.

---

## Metrics

Metrics are tools, not laws. They stop impossible jumps and mismatched art swaps; they do not guarantee a good room. When player movement changes, update this section and the metrics gym together.

### Player metrics (current prototype)

Values from `PlayerCharacter` / movement modules. Re-measure in a gym after any locomotion change.

| Metric | Value | Notes |
| --- | --- | --- |
| Capsule width × height | `1.0 × 2.0` | Radius `0.5`, height `2`, center at `y = 1` |
| Max ground speed | `8` u/s | `MoveModule.MaxStableSpeed` |
| Gravity | `-30` on Y | `CharacterMovementController` |
| Jump launch speed | `12` | Full hold apex ≈ **`2.4`** (`v² / 2g`); jump-cut lowers this |
| Air jump | `12`, max `1` | Same apex budget as ground jump when held |
| Wall jump | up `12`, push `10` | Lateral escape / climb tool |
| Dash | speed `36`, duration `0.12`, cooldown `0.35` | Horizontal distance ≈ **`4.32`** while dashing. A press stays armed for `0.1` when the dash cannot start yet. I-frames last **`0.32`**: the dash plus the `0.2` afterimage fade. |
| Backstep | speed `54`, duration `0.08`, cooldown `0.85` | Horizontal distance ≈ **`4.32`**, the same ground as a dash. Facing stays toward the threat. Ghosts use the dash afterimage. I-frames last **`0.28`**: the hop plus the `0.2` afterimage fade. Velocity is cleared when the hop ends. |
| Coyote / buffer | `0.1` / `0.1` | Forgiveness; do not design “pixel” ledges that need them |

**Comfort bands (working guidelines until gym-locked):**

| Use | Guideline |
| --- | --- |
| Easy step / hop | `≤ 1` high |
| Standard jump-up platform | `2` high (inside full-jump budget with margin) |
| Max intentional single jump-up | `2` high; treat `2.4` as hard ceiling, not a design target |
| Short gap (walk/run) | `1–2` wide |
| Dashable gap | about `4` wide with landing forgiveness; test both facing directions |
| Minimum playable headroom (non-arena) | `3` (player is `2` tall; swing / jump clearance) |
| Arena wall + ceiling height | **min `4`, prefer `6`** — required containment; see Arena containment |
| Wall-jump channel width | start near `2–3`; verify both wall normals and camera framing |

Do **not** place ledges that look reachable but sit just above jump apex. Fake affordances train distrust.

### Building metrics (side-view rooms)

Codify experience, not real-world architecture. Game spaces should feel consistent at *player* scale.

| Element | Working size | Intent |
| --- | --- | --- |
| Grid cell | `1×1×1` | Default construction atom |
| Floor thickness | `1` | Readable ledge tops; easy snapping |
| Wall thickness | `1` | Collision honesty; kit reuse |
| Flat Combat Room / Elite arena width | ~`16–28` | Room to kite without losing the fight off-camera |
| Arena height (floor→ceiling) | **min `4`, prefer `6`** | Walls + ceiling; player cannot jump out |
| Raised band / loft | `2–3` above main floor | Optional second band; keep under the arena ceiling; climb path obvious |
| Door / gate aperture | `2` wide × `3` high | Clear enter/exit read |
| Shop / Event alcove | smaller, quieter footprint | Rest beat; lower combat intensity |
| Traversal shaft | taller than combat arenas | Vertical expression without becoming every room |

Combat metrics (spawn distances, safe radii, Elite personal space) stay open until encounter tooling lands. Prefer marking spawn volumes in the whitebox over hardcoding numbers here.

### Metrics gym

Maintain a developer-only playground scene that shows:

- Jump heights (`1`, `2`, near-max)
- Gap widths (walk, run, dash)
- Wall-jump shafts
- Flat arena shells at min (`4`) and preferred (`6`) ceiling height, plus width variants
- One lofted band example that cannot climb out onto the roof
- Door / gate apertures in an enclosed shell

Play the gym after locomotion changes before art-passing rooms. Optional later: ProBuilder-sized ruler prefabs that display dimensions in-editor.

---

## Principles (adapted for this game)

Synthesized from common level-design practice and adapted to a side-view roguelite. Ignore FPS / Fortnite / UEFN-specific construction advice; keep the underlying ideas.

### 1. Fun to navigate (not merely easy)

Movement should feel good *through* the space: clean landings, fair gaps, satisfying wall-jumps, dash lines that reward intent. Convenience without expression is a hallway; expression without fairness is a trap.

### 2. Show, don’t explain

Prefer spatial communication over UI text. Use silhouette, light/dark contrast (even in greybox via massing), door shapes, and enemy placement to say “fight here,” “rest here,” “exit there.” Explicit, implicit, and emergent narrative all matter; rooms enable emergent stories by offering choices—without offering so many that the player stalls.

### 3. Goal clear, method open

Every beat answers “what am I doing?” (clear room, survive Elite, reach gate, pick a reward). Leave multiple approaches when the kit supports them (high road / low road, aggressive clear vs kiting, wall-jump skip). Improvisation should be rewarded, not punished.

### 4. Constant teaching

Human brains enjoy learning patterns. Stretch **learn → use → stress → twist** across a region, not only inside one room. A loft that is safe cover in a combat room can become a sniper perch for an Elite later.

### 5. Surprise and uncertainty

Vary intensity: crescendos and troughs, not a flat max-combat slog. Flip comfort (open → choke, low → high band, quiet Shop → sudden Event). Risk new layouts early in whitebox; paper certainty is fake.

### 6. Empower the player

Spaces should make the fantasy true: skilled movement and aimed combat feel badass. Avoid “shopping list” rooms that only exist to deliver chores. Let strong builds *break* encounters in readable ways—without making the geometry illegible.

### 7. Easy, medium, and hard coexist

Support dynamic skill expression: safe floor routes, optional air / wall paths, greedy positioning that pays more risk. In a roguelite, difficulty also comes from build state—design rooms that stay fair for weak kits and interesting for broken ones.

### 8. Efficiency and modularity

Finite time and art budget: design **mechanic-driven encounter shells**, not unique snowflakes per seed. Reuse kits; when players revisit geometry (Home, shortcuts, bi-directional routes), change the *gameplay* on the return path rather than demanding unique meshes.

### 9. Design for emotion

Work backward from the feeling:

| Feeling | Spatial moves (examples) |
| --- | --- |
| Refuge | Low ceiling Shop, enclosed walls, single entrance |
| Pressure | Narrow floor, spawn from both sides, limited jump outs |
| Wonder | Reveal: choke → wide vista band (use sparingly in side-view) |
| Vertigo / hope | Tall climb with a reward ledge (Traversal / Event, not every Combat Room) |
| Dread | Long approach, obscured Elite entrance, oppressive mass above |

### 10. Mechanics drive layout

Showcase run, jump, dash, wall-jump, face-aimed attacks, and room-clear rewards. Do not import cover-shooter or battle-royale layout habits that fight side-view combat. If a shape does not create a decision with our verbs, cut it.

### Fundamentals checklist (engine-agnostic)

Before calling a room done in whitebox:

| Check | Pass looks like |
| --- | --- |
| Restrictions / goals / context | You know the Room type, region beat, and what must be taught or avoided |
| Critical path | Shortest clear-the-room line is fair and obvious |
| Golden path | The route you *want* most players to take still feels best |
| Off-path | Intentionally stray routes still resolve (no softlocks, no invisible walls) |
| Flow | Enter → fight / choose → exit reads without a tutorial popup |
| Landmark | One memorable shape or prop proxy so the room is distinguishable in a run |
| Affordances | Ledges you can reach look reachable; hazards read as hazards |
| Scale | Measured against the gym, not against real-world architecture |
| Exits | Combat Rooms don’t trap without a telegraph; Shops don’t feel like arenas |
| Containment | Arena has walls + ceiling at ≥`4` (prefer `6`); jump / wall-jump cannot escape |
| Corners sealed | Every outer wall–floor and wall–ceiling junction is solid; no missing `1×1` corner cells or stepped notches |
| Camera clear | No solid geometry walls off the camera; play plane stays fully readable in Game view |
| Form follows function | Art pass later must preserve collision and sightlines locked here |

---

## Process

### 1. Pre-production (short)

For each room or encounter shell, write three lines:

1. **Experience goal** — “Player should [learn / feel / do] …”
2. **Room type** — Combat Room (Horde is one kind) / Elite / Boss / Shop / Event / Traversal
3. **Restrictions** — must teach X, no heavy verticality, uses wall-jump, etc.

Optional: a one-minute parti thumbnail (core shape) and a beat list (enter → wave 1 → gate → reward).

### 2. Layout

- Side-view plans can be a side elevation or a simple strip storyboard; top-down alone lies about jumps.
- Mark critical path, spawn bands, exit, and any second height band.
- Keep drawings boxy and grid-aligned—the paper should look like the ProBuilder room you will build.

### 3. Whitebox

- ProBuilder (or equivalent) on the Unity grid, `1×1×1` multiples, default ProBuilder URP material.
- Block collision and player routes only. No set dressing pass yet.
- Seal wall–floor and wall–ceiling corners so the outer shell has no missing corner cells.
- Name areas (Gate, Pit, Loft, Alcove) so callouts survive into prefabs.

### 4. Playtest before art

- Solo pad test: movement only, then with combat.
- Watch for: unreachable ledges, camera losing the player, spawn unfairness, dead space, accidental softlocks, jump / wall-jump escapes over arena rims, foreground meshes walling off the camera.
- Prefer a **pile of beats**: many small encounter shells, keep the ones that sing, sequence them into regions with teach / test / twist.

### 5. Art pass constraints

- Environment art supports the locked metrics and sightlines; it does not renegotiate jump heights quietly.
- Landmark readability stays after dressing.
- Collision proxies remain honest to the whitebox silhouettes players learned.

---

## Encounter Shell Guidance

Aligned with the core loop’s room types. **Combat Room** is the general term for a Room with regular combat. **Horde** is one kind of Combat Room: enemies swarm the player and try to overwhelm them.

| Type | Spatial job | Whitebox notes |
| --- | --- | --- |
| Combat Room | Readable kite space, clear floors. Horde: open floor and clear lanes to kite a swarm | Enclosed shell (walls + ceiling ≥`4`, prefer `6`); flat first; optional loft under the ceiling |
| Elite | Spotlight arena, telegraph space | Same containment; slightly tighter or more authored; one strong landmark |
| Boss | Set piece | Same containment; unique massing OK; still grid-snapped where possible |
| Shop | Rest, lower intensity | Enclosed, obvious non-combat; soft lighting later |
| Event | Risk / story beat | One clear gimmick; don’t bury the choice |
| Traversal | Express jump / dash / wall-jump | Vertical OK; keep rewards and exits readable |

**Pacing across a region:** alternate pressure and relief (Combat Room → Combat Room → Elite → Shop/Event → Combat Room → Boss). Rooms should support that rhythm: not every space at maximum intensity.

---

## Anti-Patterns

- Organic sculpted caves as the default combat mesh (hard to kit, hard to read in side-view).
- Decoration that only look climbable.
- Arena so wide the camera and threat reading fall apart.
- Open-top arenas, rim walls under `4`, or any climb/jump path onto the roof.
- Unbuilt corners: missing `1×1` cells or stepped L-notches where walls meet floors or ceilings.
- Foreground walls, deep Z slabs, or props that wall off the camera view of the play plane.
- Every room as a vertical gauntlet.
- Unique hero geometry for random filler encounters.
- Final materials / lighting used to “fix” a broken whitebox.
- Copying FPS cover lanes or BR POI habits into side-view arenas.
- Designing to real-world meterage instead of player feel and the gym.

---

## Open Items

Track here until locked in the gym / combat docs:

1. Exact arena widths after camera framing is final (height floor is locked: min `4`, prefer `6`).
2. Fall damage / lethal drop heights (if any).
3. Spawn-distance and safe-radius combat metrics.
4. Modular kit catalog (floor, wall, loft, gate, pit pieces) once whitebox vocabulary stabilizes.
5. Metrics gym scene path in the project.

---

## Sources & Further Reading

Project-specific rules above take priority. These informed the principles:

- [10 Principles for Game Level Design](https://better-question.medium.com/10-principles-for-game-level-design-337c6c966bb0) (Dan Taylor / summary by Moon)
- [Level Design Fundamentals](https://dev.epicgames.com/community/learning/tutorials/3VKJ/unreal-engine-fortnite-level-design-fundamentals) (Epic; use engine-agnostic ideas only)
- [The Level Design Book — Introduction & Process](https://book.leveldesignbook.com/introduction) (metrics, layout, blockout, pacing, pre-production)

Internal: [`core-gameplay-loop.md`](./core-gameplay-loop.md)
