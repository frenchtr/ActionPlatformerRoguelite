# Core Gameplay Loop

## Pitch

A side-view action platformer roguelite that combines **Hades-like encounter structure and intentional combat** with **Vampire Survivors–like buildcrafting**. Players chain rooms, draft power through abilities/weapons/relics, and hunt broken synergies. Movement is expressive (run, jump, dash, wall-jump); combat emphasizes **timing and aiming**, not autofire.

**Tone lean:** dark fairytale fantasy.

**Session target:** roughly Hades-length (~20–40 minutes per successful run).

---

## Player Fantasy

Fun comes from two equal pillars:

1. **Fast-paced hack-and-slash action** — readable fights, committed verbs, skillful movement.
2. **Buildcrafting** — stacking abilities, evolutions, and relics until the run feels unfair in the player's favor.

Start with **one character, many builds**. Expand later to a small roster (about 3–5).

---

## Loop Overview

```
Meta hub
  → start run (weapon / starting kit TBD)
    → encounter chain (hordes, elites, events, shops)
      → boss
        → next region / escalate
          → final boss (win)  OR  death
            → bank meta currency
              → permanent upgrades / unlocks
                → back to hub
```

### Micro loop (in a fight)

1. Enter arena (mostly flat; light verticality only when it improves the fight).
2. Read threats; move with jump / dash / wall-jump.
3. Aim and time **weapon attacks**; use **ability** and **dash-strike** for burst/space.
4. Clear room → choose reward → continue.

### Macro loop (in a run)

Hordes → Elite → Hordes → Boss, with shops/events woven between. Density and reward quality escalate across regions.

### Meta loop (between runs)

Death (or victory) grants **meta currency** spent on **permanent upgrades** and unlocks so the next run is different—not only stronger.

---

## Combat Pillars

| Pillar | Direction |
|---|---|
| Action feel | Hack-and-slash (Hades energy in a side-view platformer) |
| Strategy feel | Survivors-like synergy hunting |
| Autofire | **None in v1** (revisit later) |
| Skill expression | Timing, aiming, spacing, movement |
| Combos | Few; at least **Dash + Attack** (dash-strike style) |
| Arenas | Lean flat first; add vertical bands when needed |

### Control budget

Keep inputs small for gamepad and possible mobile later.

**Working assumption (pending final lock):**

| Input | Role |
|---|---|
| Move | Locomotion |
| Jump | Jump |
| Dash | Dash; combines with Attack for dash-strike |
| Backstep | Retreat opposite facing; own i-frames; facing stays on the threat |
| Attack | The equipped weapon decides. A heavy swing taps for the light and holds for the heavy. The bow taps for a short shot and holds to draw. |
| Ability | One signature/active ability button |

**Build depth ≠ more buttons.** Many equipped effects can exist as passives/evolutions; only a tiny set are hotkeyed.

> Open: exact button model (1 vs 2 ability buttons), aim model (facing-only vs stick aim vs vertical tilts).

---

## Power Fantasy Objects

Three player-facing power types:

### Weapon

Always-available primary attack. Defines *how you hit* (range, cadence, arc). Chosen or granted at/near run start (exact flow TBD).

### Ability

Active skills with player timing (cooldown, charges, or similar). Target **few actives** in the loadout—ideally **1** hotkeyed ability in v1, with room to grow carefully toward a small set (hard cap mindset: well under 4–6 simultaneous hotkeys).

### Relic

Passive, always-on rules. The main “broken law of physics” layer (on-hit effects, zones, multipliers, rule changers).

### Evolutions

Transformations of a weapon or ability when prerequisites are met (other abilities, relics, or explicit draft choices). Primary vehicle for survivors-like “build came online” moments.

**Reward tension:** mid-run “new active ability” fights the button budget. Prefer upgrades/evolutions/relics; treat brand-new actives as rare or replacement picks.

> Open: evolution trigger (auto-merge vs explicit evolve choice vs shop-only).

---

## Run Structure (Hades-like)

### Encounter types

| Type | Purpose | Typical payout |
|---|---|---|
| Horde | Core combat + build fuel; many simple enemies | Minor upgrade / relic / gold |
| Elite | Spotlight fight; 1 elite + escorts | Higher-rarity relic or evolve offer |
| Boss | Region gear-check + setpiece | Major power / key progression |
| Shop | Spend gold; intentional build shaping | Purchases |
| Event | Risk/reward, story, odd modifiers | Variable |

### Working cadence (per region)

1. Horde
2. Horde
3. Elite
4. Shop or Event
5. Horde
6. Boss

Repeat across ~2–3 regions → final boss for full-length runs.

### Enemy mix

- **Hordes:** many weak enemies with simple verbs (survivors density without unreadable particle soup).
- **Elites / bosses:** fewer foes, stronger telegraphs, complex patterns.
- Side-view readability rules: cap simultaneous complex threats; prefer waves inside a room over infinite spawn mush.

> Open: concrete on-screen density targets; exact region count; win condition details beyond “clear final boss.”

---

## Rewards (in-run economy)

**Offering.** A choice presented in the offering window. The overlay, the queue, the pending badge, reroll, and the title "Choose an Offering" are Offerings.

**Boon.** An upgrade applied to the character that lasts until the run ends. Relic, evolution, stat upgrade, weapon upgrade, ability upgrade, and max-health increase are kinds of Boon. The shop, the starter kit, and event rewards can grant a Boon without opening the window.

**Heal.** An Offering with an instant effect and no Boon. Mending, Second Wind, and Vital Surge stay heals. They leave the run-build list and the active-icon HUD.

A prerequisite can require an owned boon, a unique heal, or the equipped starting weapon. Until it is met, the choice stays hidden from the window, the shop, and event rewards.

Meta upgrades stay between-run purchases. The meta asset "Offering Reroll" stays an Offering, because it adds rerolls to the window.

First-pass reward vocabulary:

- New / replacement **abilities** (rare, careful)
- **Ability or weapon upgrades / evolutions**
- **Relics**
- **Gold** → shops
- Occasional **heal / sustain** as substitutes

**Proposed vertical-slice trio:** relic draft, ability upgrade/evolve, gold (shop). Heal as occasional stand-in.

Avoid raw stat sticks as the dominant reward—synergy discovery is the strategic fun.

**Rarity** is the card frame and the ceiling: Common (white), Uncommon (green), Rare (blue), Epic (purple), Legendary (orange).

**Rank** is how many times that Boon has been taken. Common stacks without a cap, and each take applies its effect again. A finite cap is the take limit. Mana Barrier is the absolute case: each rank replaces the share of a hit paid from mana (10%, 25%, 50%, 100%) instead of adding a second barrier. At 100%, mana pays the hit and health pays whatever mana cannot cover.

Offering hands are a recipe of three cards, then shuffled. A horde deals two Commons and a featured card. An elite deals Uncommon, Rare, and a featured card. A boss deals Rare, Epic, and Legendary. Build tags still choose the featured card: the draft prefers `LeanToward` and skips `Drop`. Commons stay an unweighted pair. An empty slot becomes a heal.

The shop prices a Boon by rarity, then multiplies by the rank on offer. Kind prices remain the fallback. The shop does not sell a Legendary.

Heals (Mending, Second Wind, Vital Surge) and meta purchases stay off this ladder.

> Open: full reward table, whether weapons can be swapped mid-run.

---

## Failure, Meta, and Progression

On death (and likely on victory), the player earns **meta currency**.

Spend on permanent progression such as:

- **Unlocks** — weapons, abilities, relics entering the pool; shop/event types
- **Comfort** — starting gold, QoL, limited safety nets
- **Light power** — small bonuses with caps (do not trivialize synergy play)

Characters beyond the first are a **later** unlock/expansion goal, not a v1 requirement.

> Open: currency fantasy name; exact upgrade tree; what persists vs what is run-only.

---

## Spatial / Presentation Assumptions

- Side-view action platformer.
- Movement kit includes run, jump (coyote/buffer/air jump as tuned), dash (ground + air), wall-jump.
- Combat arenas mostly compact and flat; 1–2 height bands when a fight benefits.
- Save extreme vertical gauntlets for traversal beats, events, or special bosses—not every room.

Metrics, whitebox conventions, and room-design principles: [`level-design-rules.md`](./level-design-rules.md).

---

## Out of Scope for Early Vertical Slice

- Autofire / survivors-style orbiting auto attacks
- Full multi-character roster
- Heavy vertical combat as the default
- Large hotbar of active abilities
- Final art/setting bible (tone lean is enough)

---

## Proposed v1 Vertical Slice

Enough to prove the loop:

1. One character
2. One weapon + one ability + dash-strike
3. Small relic pool (~6–8) and a few evolutions (~2–3)
4. Room types: horde, elite, shop
5. One boss
6. Death → meta currency → a handful of permanent upgrades
7. Flat greybox arenas; dark fairytale placeholder fiction

If that slice feels good, expand regions, reward variety, vertical arenas, autofire experiments, and additional characters.

---

## Open Questions (do not block this doc)

1. Final control scheme (ability button count; interact mapping).
2. Aim model (facing vs stick aim vs up/down tilts).
3. Run-start loadout (weapon only vs weapon + signature ability vs weapon pick).
4. Evolution trigger rules.
5. Exact horde density and wave rules.
6. Remaining reward-table and shop-stock details. Rarity and rank are decided.
7. Meta currency identity and upgrade list.
8. Setting specifics within dark fairytale fantasy.
9. Precise win path (regions, final boss, optional endless).

---

## Design North Stars (use when deciding)

1. **Buttons stay scarce; builds still go crazy.**
2. **Action is aimed and timed; strategy is synergistic.**
3. **Hades structures the run; Survivors structures the power fantasy.**
4. **Readable density over chaotic screen fill.**
5. **Meta enables variety and comfort before raw power.**
