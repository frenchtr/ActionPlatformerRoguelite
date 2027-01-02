# Abilities

Working rules for the player's equipped Ability. Use with [`core-gameplay-loop.md`](./core-gameplay-loop.md). Verb feel stays current as playtests change numbers; the jobs and fight rules stay stable.

**Loadout:** one Ability.  
**Input:** one Ability button.  
**Aim:** facing. Left or right chooses the side.  
**Camera:** side-view. Ability movement stays on the XY play plane.

These four verbs replace Pulse and Arc. Rolling Thunder stays in the catalog. Pulse and Arc have left the Loadout.

Prototype source: throwaway branch `prototype/ability-verbs`. Production work starts from `main` and this page. Do not merge the prototype branch.

---

## Shared rules

- An Ability starts a readable fight event. The player should see the wind-up, the hit, and the recovery.
- Targeting uses facing and the current camera view. A small screen-edge margin still counts as on-screen, so a foe just leaving the frame can be hooked or marked.
- Teleports, pulls, blinks, and plunges keep the player's Z on the play plane. Depth stays a readability rail, as in [`level-design-rules.md`](./level-design-rules.md).
- Each Ability has a unique thematic icon on the ability HUD and in the Home Loadout.
- Mana is the spend. Cooldown or charges gate the next cast.
- Ability cost is the baseline that keeps Ability in later fights. A full mana bar lasts more than two casts. Rest and recovery Boons stay optional Sustain. They are not the way Ability returns to the fight.
- God Mode may freeze mana for debugging. That rule is not player-facing Ability design.

### Ability HUD

The ability indicator shows whether the Ability can be cast.

- **Cooldown:** a clock wipe darkens the icon until the Ability is ready, in the World of Warcraft style.
- **Charges, charges remaining:** a slight dim clock while at least one charge remains.
- **Charges, empty:** the normal cooldown dim until a charge returns.
- **Charge count:** a number on the icon.

Shadowstep uses two icons: Stage 1 cloak, and Stage 2 strike. The HUD swaps them with the stage.

---

## Roster

| Ability | Job | Gate |
| --- | --- | --- |
| Skyfall | Leave the floor, pick a landing, plunge, and hold a superhero landing that blasts foes away | Cooldown |
| Grapple | Hook the nearest on-screen foe in facing, pull them in, then weapon-attack | Cooldown |
| Shadowstep | Cloak, then blink behind a marked foe and weapon-attack | Stage 1 charges; Stage 2 mana while cloaked |
| Flickering Waltz | Blink-strike a chain of on-screen foes, then return | Charges |
| Rolling Thunder | Roll a line of strikes forward until it hits a wall | Cooldown |
| Smite | Hold to infuse the Weapon, then dump every Stack on the next connecting Weapon hit | Cooldown |

Pulse and Arc are retired. The Loadout lists Skyfall, Grapple, Shadowstep, Flickering Waltz, Rolling Thunder, and Smite. A missing or unknown save id equips Skyfall.

Smite is a hold-to-channel Ability. Design, starting values, and look-and-feel assets live in [`smite-ability.md`](./smite-ability.md).

---

## Skyfall

Fantasy: leap out of the fight, mark the ground, and come down like a held superhero landing.

1. Cast. Camera follow moves onto a mark anchor that starts at the player and travels to the landing mark, so Cinemachine damping carries the shot across. The player launches up and across toward the mark with i-frames, vanishes, and stays inside the arena.
2. A landing mark appears on the ground slightly ahead in facing. Left and right slide that mark along the ground surface.
3. The camera stays on the mark through aim and plunge.
4. After a short delay the player appears above the mark. Control of the mark ends. The player plunges, accelerating on an exponential curve.
5. Impact is a held landing: fall pose, squash on the visual only, an expanding pulse sphere, and a camera kick.
6. The pulse damages foes in radius and launches them away on a slower, readable arc while the landing pose is held.
7. Collision and control return as the slam shake is nearly settled.
8. If the cast is interrupted, leftover marks, camera follow, hidden visuals, i-frames, and collision restore with the player.

Skyfall changes the Cinemachine Follow target from cast, keeps that follow on the landing mark through aim and plunge, then restores the player follow.

Prototype-tuned starting values: leap `0.18s`, leap height `10`, mark lead `2`, aim `1s`, plunge height `12`, plunge start speed `72`, plunge accel `28`, impact radius `2.8` (the landing mark matches it), damage `55`, knock distance `3.2`, knock time `0.62s`, knock height `1.45`, land hold `0.22s`, camera kick `1.8`.

---

## Grapple

Fantasy: yank a foe into a committed weapon hit.

1. Cast. Hook the nearest on-screen enemy in facing, including the screen-edge margin.
2. If no valid foe is in facing on screen, the cast misses and ends.
3. The hooked enemy is suppressed for the pull: they cannot act while being dragged in.
4. The pull stays on the XY play plane and brings the enemy to a point in front of the player.
5. On arrival the player faces the enemy and performs a weapon attack. That attack deals double damage and stuns.
6. The enemy stays suppressed until the arrival hit resolves.

Prototype-tuned starting values: screen-edge margin `0.12` viewport, pull speed `22`, arrive distance `1.15`, stun `1s`.

---

## Shadowstep

Fantasy: vanish in plain sight, then appear behind a foe and strike.

Two stages share one Ability button.

**Stage 1 — cloak**

- Cast cloaks the player and applies the Invisibility Condition. Enemies lose the player as a target.
- A Halo-style camo keeps the player's silhouette visible so the player can still read position and weapon reach.
- The cloak lasts until it breaks. It has no duration timer.
- Stage 1 spends a charge and no mana. Shadowstep has 2 charges.
- After a successful cloak, Stage 2 is ready immediately. Stage 2 spends mana and no charge.
- The HUD Stage 1 icon is the shadows icon. The Condition tracker shows the Invisibility icon while the Condition is on the player.

**Stage 2 — strike**

- Stage 2 requires a nearest on-screen enemy in facing, including the screen-edge margin, and enough mana.
- If no valid foe is in facing on screen, Stage 2 does nothing. Mana is not spent, the player stays cloaked, and Stage 2 stays ready.
- If mana is short, Stage 2 does nothing. The player stays cloaked.
- A successful strike spends mana, blinks the player behind the marked enemy's facing, on the XY play plane, faces the enemy, then performs a weapon attack.
- That strike is a guaranteed backstab, including backstab damage and Boon effects that key off a hit from behind.
- The strike ends the cloak and returns Shadowstep to Stage 1.
- The strike opens a short hidden Kill Credit window on the player. If the marked enemy dies during that window, Shadowstep grants a charge, even when a later hit finishes the kill.
- The player can leave the cloak without paying mana by landing a hit, taking damage, or swapping the Ability.

**Cloak break**

- Taking damage, landing a hit, performing the strike, or swapping the Ability breaks the cloak.
- A weapon attack that misses is not a hit. The player stays cloaked.
- Losing the cloak removes the Invisibility Condition and returns Shadowstep to Stage 1.
- The HUD icon follows the stage. The charge count is on the icon. Stage 2 does not show the charge clock.

Prototype-tuned starting values: `2` charges, `8s` recharge, Stage 2 mana `75`, Kill Credit window `1s`, screen-edge margin `0.12` viewport, behind offset `1.25`.

---

## Flickering Waltz

Fantasy: a charge-gated flurry of blink-strikes that splits across the pack.

1. Cast. The player gains i-frames. Hits split across on-screen enemies.
2. The hit chain is nearest-first from the cast origin, then round-robins living foes in that chain until the hit count is spent or no living foe remains.
3. Each blink appears on the side of the next enemy furthest from the player. Facing turns toward that enemy.
4. A short pause sits between blinks so each strike reads.
5. Blink destinations stay on the player's XY play plane.
6. Each strike opens a short hidden Kill Credit window on the player. If that struck foe dies during the window, the Waltz grants a charge.
7. When the chain ends, the player returns to the cast position on the same play plane.

Prototype-tuned starting values: `10` strikes, `3` charges, `8s` recharge, strike interval `0.15s`, side offset `1.2`, damage `18`, Kill Credit window `1s`.

---

## Enemy reactions

Shared AI yield rules live here so Horde, Elite, and Boss all obey the same Ability states. Architecture stays in [`boss-ai.md`](./boss-ai.md).

- A cloaked player is hidden from enemy targeting and movement. The camera still sees the camo silhouette.
- A Grapple-suppressed enemy stops attacking and moving under its own AI until the pull and arrival hit finish.
- Skyfall knockback and stun interrupt the current enemy verb long enough for the launch or stun to read.

---

## Out of scope for this page

- Prototype overlay, `[` / `]` cycling, and throwaway delivery code
- God Mode mana freeze, except as a debug note above
- New Ability buttons, stick aim, or vertical tilts
- Evolutions and Boons that modify these verbs. An Evolution still has to change how the Ability behaves, as in [`core-gameplay-loop.md`](./core-gameplay-loop.md).
