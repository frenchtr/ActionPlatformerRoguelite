# Core Gameplay Loop

## Pitch

A side-view action platformer roguelite that combines **Hades-like encounter structure and intentional combat** with **Vampire Survivors–like buildcrafting**. Players chain rooms, draft power through abilities/weapons/Boons, and hunt broken synergies. Movement is expressive (run, jump, dash, wall-jump); combat emphasizes **timing and aiming**, not autofire.

**Tone lean:** dark fairytale fantasy.

**Session target:** roughly Hades-length (~20–40 minutes per successful run).

---

## Player Fantasy

Fun comes from two equal pillars:

1. **Fast-paced hack-and-slash action** — readable fights, committed verbs, skillful movement.
2. **Buildcrafting** — stacking abilities, evolutions, and Boons until the run feels unfair in the player's favor.

Start with **one character, many builds**. Expand later to a small roster (about 3–5).

---

## Loop Overview

```
Home
  → start run (Weapon / Loadout TBD)
    → Sequence (Combat Rooms, Elites, Events, Shops)
      → Boss
        → next region / escalate
          → final Boss (win)  OR  death
            → bank Keepsakes
              → Home Upgrades / Unlocks
                → back to Home
```

### Micro loop (in a fight)

1. Enter arena (mostly flat; light verticality only when it improves the fight).
2. Read threats; move with jump / dash / wall-jump.
3. Aim and time **weapon attacks**; use **ability** and **dash-strike** for burst/space.
4. Clear room → choose reward → continue. A Horde clear opens a Hand.

### Macro loop (in a run)

Combat Rooms → Elite → Combat Rooms → Boss, with Shops/Events woven between. Density and reward quality escalate across regions.

### Meta loop (between runs)

Death (or victory) grants **Keepsakes** spent on **Home Upgrades** and **Unlocks** so the next run is different—not only stronger.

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
| Ability | One Ability button. Facing aim. Verb rules live in [`abilities.md`](./abilities.md). |

**Build depth ≠ more buttons.** Many equipped effects can exist as passives/evolutions; only a tiny set are hotkeyed.

> Open: exact button model (1 vs 2 ability buttons). Weapon aim (facing-only vs stick aim vs vertical tilts) stays open. Ability aim is facing.

---

## Power Fantasy Objects

Three player-facing power types:

### Weapon

Always-available primary attack. Defines *how you hit* (range, cadence, arc). Chosen or granted at/near run start (exact flow TBD).

### Ability

Active skills with player timing (cooldown, charges, or similar). Target **few actives** in the loadout—ideally **1** hotkeyed ability in v1, with room to grow carefully toward a small set (hard cap mindset: well under 4–6 simultaneous hotkeys).

An Ability should start a readable fight event, with a wind-up, a hit, and a recovery the player can see. Pulse and Arc are retired in favor of Skyfall, Grapple, Shadowstep, and Flickering Waltz. Rolling Thunder stays. Full verb rules: [`abilities.md`](./abilities.md).

### Passive Boon

A Boon that adds a passive, always-on rule. The main “broken law of physics” layer (on-hit effects, zones, multipliers, rule changers).

### Evolutions

An Evolution transforms a Weapon or an Ability when its Prerequisite is met. It is the primary vehicle for survivors-like “build came online” moments.

An Evolution changes how that Weapon or Ability behaves in a fight. After the player takes it, the next fight should play differently in a way they can name: a new verb, a new hit rule, a new movement, or another readable change in play. A damage bump, a cooldown cut, a mana cut, or another number-only change is a Weapon Upgrade, an Ability Upgrade, or a Stat Upgrade.

The two current Evolutions do not yet meet this rule. Crimson Brand adds Weapon damage after Keen Edge. Spell Echo shortens Ability cooldown after Haste.

**Reward tension:** mid-run “new active ability” fights the button budget. Prefer upgrades, Evolutions, and Boons. Treat brand-new actives as rare or replacement picks.

> Open: evolution trigger (auto-merge vs explicit evolve choice vs Shop-only).

---

## Run Structure (Hades-like)

### Room types

A **Combat Room** is a Room with regular combat. Its rule sets how the player clears it. **Horde** is one kind of Combat Room: many simple enemies swarm the player and try to overwhelm them. Horde does not mean every combat Room that is not an Elite or a Boss. Other Combat Room kinds can be added later.

| Type | Purpose | Typical payout |
|---|---|---|
| Combat Room | Core combat + build fuel; the rule of the Room sets the fight. Horde is one kind | Horde Hand / Gold |
| Elite | Spotlight fight; 1 elite enemy + escorts | Higher-rarity Boon or Evolution offer |
| Boss | Region gear-check + setpiece | Major power / key progression |
| Shop | Spend Gold; intentional build shaping | Purchases |
| Event | Risk/reward, story, odd modifiers | Variable |

### Working cadence (per region)

1. Combat Room
2. Combat Room
3. Elite
4. Shop or Event
5. Combat Room
6. Boss

Repeat across ~2–3 regions → final Boss for full-length runs.

### Enemy mix

- **Hordes:** many weak enemies with simple verbs that swarm the player (survivors density without unreadable particle soup).
- **Elites / Bosses:** fewer foes, stronger telegraphs, complex patterns.
- Side-view readability rules: cap simultaneous complex threats; prefer waves inside a room over infinite spawn mush.

> Open: concrete on-screen density targets; exact region count; win condition details beyond “clear final Boss.”

---

## Rewards (in-run economy)

**Offering.** A source of a Reward, presented as a card to choose. One card in the Offering Window is one Offering. An Offering is not a Reward.

**Boon.** A lasting upgrade to the player's build. A Boon stays active until the run ends. Kinds: Passive Boon, Ability Upgrade, Weapon Upgrade, Evolution, Stat Upgrade, and Max Health. The Shop, the Loadout, and Event rewards can grant a Boon without opening the Offering Window.

**Heal.** A Reward that restores health at once and leaves no lasting Boon. Heals: Lay on Hands, Second Wind, and Healing Draught. They leave the run-build list and the active-icon HUD.

A Prerequisite can require an owned Boon, a unique Heal, or the equipped Weapon. Until it is met, the choice stays hidden from the Offering Window, the Shop, and Event rewards.

Home Upgrades stay between-run purchases. The asset "Offering Reroll" stays an Offering, because it adds Rerolls to the Offering Window.

First-pass reward vocabulary:

- New / replacement **abilities** (rare, careful)
- **Ability or Weapon Upgrades / Evolutions**
- **Passive Boons**
- **Gold** → Shops
- Occasional **Heal / Sustain** as substitutes

**Proposed vertical-slice trio:** Boon draft, Ability Upgrade or Evolution, Gold (Shop). Heal as occasional stand-in.

Avoid raw stat sticks as the dominant reward—synergy discovery is the strategic fun.

**Rarity** is the card frame and the ceiling: Common (white), Uncommon (green), Rare (blue), Epic (purple), Legendary (orange).

**Rank** is how many times that Boon has been taken. Common stacks without a cap, and each take applies its effect again. A finite cap is the take limit. Aegis is the absolute case: each rank replaces the share of a hit paid from mana (10%, 25%, 50%, 100%) instead of adding a second barrier. At 100%, mana pays the hit and health pays whatever mana cannot cover. Rank does not decide which Encounter may offer a Boon. A Recipe slot accepts a Boon by Rarity.

A Hand follows a Recipe of three cards, then shuffles. A Horde clear opens a Horde Hand: two Commons and a Featured card. A level-up uses that same Horde Recipe. An Elite deals Uncommon, Rare, and a Featured card. The Elite Uncommon slot accepts a first-rank Uncommon. An Elite Hand always contains at least one Rare-or-better Boon. Elite Featured is Rare, Epic, or Legendary. The player may still pick Uncommon or Heal. A Boss deals Rare, Epic, and Legendary. Featured deals a Boon that changes a fight rule. Build Tags still choose the Featured card: the draft prefers `LeanToward` and skips `Drop`. Commons stay an unweighted pair. An empty slot becomes a Heal. A Heal fallback cannot erase the last Rare-or-better card from an Elite Hand.

The Shop sets the Price of a Boon by Rarity, then multiplies by the Rank on offer. Kind prices remain the fallback. The Shop does not sell a Legendary.

Heals (Lay on Hands, Second Wind, Healing Draught) and Home Upgrades stay off this ladder.

> Open: full reward table, whether weapons can be swapped mid-run.

---

## Failure, Meta, and Progression

On death (and likely on victory), the player earns **Keepsakes**.

Spend on permanent progression such as:

- **Unlocks** — Weapons, Abilities, Boons entering the pool; Shop/Event types
- **Comfort** — starting Gold, QoL, limited safety nets
- **Light power** — small bonuses with caps (do not trivialize synergy play)

Characters beyond the first are a **later** unlock/expansion goal, not a v1 requirement.

> Open: Keepsakes payout rules; exact Home Upgrade tree; what persists vs what is run-only.

---

## Spatial / Presentation Assumptions

- Side-view action platformer.
- Movement kit includes run, jump (coyote/buffer/air jump as tuned), dash (ground + air), wall-jump.
- Combat arenas mostly compact and flat; 1–2 height bands when a fight benefits.
- Save extreme vertical gauntlets for Traversal beats, Events, or special Bosses—not every room.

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
3. Small Boon pool (~6–8) and a few Evolutions (~2–3)
4. Room types: Combat Room (starting with Horde), Elite, Shop
5. One Boss
6. Death → Keepsakes → a handful of Home Upgrades
7. Flat greybox arenas; dark fairytale placeholder fiction

If that slice feels good, expand regions, reward variety, vertical arenas, autofire experiments, and additional characters.

---

## Open Questions (do not block this doc)

1. Final control scheme (ability button count; interact mapping).
2. Weapon aim model (facing vs stick aim vs up/down tilts). Ability aim is facing.
3. Run-start Loadout (Weapon only vs Weapon + Ability vs Weapon pick).
4. Evolution trigger rules.
5. Exact Horde density and wave rules. The rules and recipes for other Combat Room kinds.
6. Remaining reward-table and Shop Stock details. Rarity and Rank are decided.
7. Keepsakes payout rules and Home Upgrade list.
8. Setting specifics within dark fairytale fantasy.
9. Precise win path (regions, final Boss, optional endless).

---

## Design North Stars (use when deciding)

1. **Buttons stay scarce; builds still go crazy.**
2. **Action is aimed and timed; strategy is synergistic.**
3. **Hades structures the run; Survivors structures the power fantasy.**
4. **Readable density over chaotic screen fill.**
5. **Meta enables variety and comfort before raw power.**
