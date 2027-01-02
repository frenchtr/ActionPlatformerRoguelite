# Smite Ability

Working design for Smite as a hold-to-channel Ability. Use with [`abilities.md`](./abilities.md). Verb feel stays current as playtests change numbers; the jobs and fight rules stay stable.

Prototype source: throwaway branch `cursor/smite-ability-prototype-084f`. Production work starts from `main` and this page. Do not merge the prototype branch.

Question the prototype settled: hold-to-channel infuse, then dump on the next connecting Weapon hit, reads as a paladin putting holy power into the Weapon and bringing it down all at once.

---

## Fantasy

Infuse the Weapon by holding Ability. Mana ticks in. Stacks land. The next connecting Weapon hit spends every Stack and bursts holy power only into foes that hit actually struck.

This replaces the old Smite Passive Boon, which made the Ability deal no damage and turned the next Weapon hit into a mana-paid triple hit or a half-damage miss.

---

## Loop

1. Hold Ability to channel. The first mana tick lands immediately.
2. Each tick reserves `1` mana. Reserved mana is spent, not free.
3. When reserved mana reaches `25`, that reservation becomes one Smite Stack on the player. Reservation resets. The channel keeps going.
4. Release before the next Stack refunds only the unfinished reservation. Completed Stacks stay.
5. The channel continues until release, mana can no longer pay the next tick, or the player dies.
6. Starting a channel begins a `0.5s` cooldown.
7. Stacks persist until a connecting Weapon hit. A missed swing keeps the Stacks.
8. The connecting Weapon hit consumes every Stack and deals bonus burst damage only to foes that Weapon attack actually hits.
9. A swing or arrow that hits several foes dumps once and bursts on each of those foes.
10. Burst at 1 Stack is already a strong hit. Each extra Stack adds more.

There are no charges and no recharge. There is no Stack cap yet.

---

## Fight rules

- Smite is not an area explosion. Nearby foes the Weapon did not hit take no burst.
- The Weapon hit still deals its own Weapon damage. The burst is extra.
- Burst is Solar when that Damage Type exists. Until then the prototype used untyped damage, with Solar as the swap.
- Death mid-hold ends the channel, refunds unfinished reservation, and cuts the charge sound.
- God Mode may freeze mana for debugging. That rule is not player-facing.

Prototype-tuned starting values: `1` mana per tick, `25` mana per Stack, `0.016s` between ticks, `0.5s` cooldown from channel start, burst `42 + 30` per extra Stack (`1`: `42`, `2`: `72`, `3`: `102`).

Ability Power scaling is not in the prototype. Glossary rule: every Ability uses Ability Power in some way. How Smite reads Ability Power is still open.

---

## HUD and Condition

- Ability HUD icon: holy sword. The button reads press, hold, and release.
- While channeling, the Ability icon pulses gold and the clock fill shows reserved mana toward the next Stack.
- After release, the Ability HUD uses the normal cooldown wipe until Smite is ready.
- Condition tracker icon: the Smite burst icon, separate from the Ability icon.
- Stacks show on the Condition. No Stack cap is shown yet.

---

## Look and feel assets

Reproduce this look from the prototype branch. Icons come from `5000FantasyIcons`. Charge and hit audio on the prototype were synthesized in memory; production should match the recipes below, not copy another game's audio.

### Icons

| Use | Asset |
| --- | --- |
| Ability HUD | `Assets/ThirdParty/5000FantasyIcons/SkillsIcons/Skillicons/Skill_standart/Paladinskill_01_hollysword.png` |
| Smite Condition | `Assets/ThirdParty/5000FantasyIcons/SkillsIcons/Skillicons/Skill_standart/Paladinskill_08_smite.png` |

The old Smite Passive Boon used `Paladinskill_27_smite`. Do not reuse that for this Ability.

### Weapon glow

Glow lives on the Weapon. No sphere pulse on cast. No yellow sphere around the player.

- Held Weapon renderers tint from gold `(1.00, 0.86, 0.35)` toward pale gold `(1.00, 0.98, 0.75)` as Stacks rise, with emission `glow * (1.4 + 0.35 * stacks)`.
- Point light on the Weapon: color `(1.00, 0.90, 0.45)`, range `1.6 + 0.25 * stacks`, intensity `1.8 + 0.7 * stacks`, no shadows.
- Looping gold motes parented to the Weapon. Particles are small, soft, and move inward.
- Charge motes: start size `0.032 + 0.003 * stacks`, start speed `-(0.20 + 0.015 * stacks)`, lifetime `0.72 + 0.03 * stacks`, emission `34 + 6 * stacks`, sphere shell radius `0.16`, radial velocity `-0.08`, start color `(1.00, 0.96, 0.82, 0.78)`.
- Color over lifetime fades in and out. Size over lifetime grows, then shrinks.
- Particle shader: Universal Render Pipeline Particles Unlit, alpha blend, ZWrite off, soft particles on. Soft radial texture. Opaque blend makes the motes read as hard squares.
- Stack lock plays a short inward cast burst on the Weapon: `8 + 2 * stacks` particles, start size `0.026 + 0.002 * stacks`, inward speed.
- Dump hit spark on the struck foe is larger and outward: start size `0.08 + 0.015 * stacks`, start speed `1.4 + 0.2 * stacks`, `10 + 3 * stacks` particles.

### Ability button

- Press: punch scale and gold tint.
- Hold: pulse, gold tint, fill shows reserved mana / `25`.
- Release: punch, then cooldown wipe if the `0.5s` gate is still running.

### Screen shake

Smite dump kicks straight down, like a slam. It does not kick along the swing. After the Stacks are gone, a normal Weapon hit returns to the usual directional shake.

### Audio

Divine charge, quieter than the hit. Charge mix sits under combat.

| Cue | Feel | Prototype mix |
| --- | --- | --- |
| Charge start | Rising holy fifth, `196` Hz to `392` Hz, `0.38s` | `0.48` |
| Charge hold | Looping choir `196 / 247 / 294 / 392 / 494` Hz with light air and `4` Hz tremolo. Pitch and volume rise with Stacks and reserved mana | start `0.24`, then `0.22 + 0.02 * rise` |
| Stack lock | Short high chime `659` Hz and `988` Hz | `0.32` |
| Charge refund | Soft falling tone `330` Hz to `196` Hz | `0.40` |
| Charge release | Falling bell `523` Hz to `262` Hz | `0.46` |
| Charge interrupt | Hold loop stops with no release sting | — |
| Smite hit | Surging holy impact: low thump, crack, then a delayed broadband wash. Not a plucked tone. About `0.95s` | `0.78 + 0.04 * stacks`, clamped to `1` |

Hit reference feel: a righteous surge of holy energy, in the spirit of a Divine Smite impact. Do not copy copyrighted audio.

---

## Out of scope for this page

- Prototype overlay and throwaway bootstrap
- Stack cap, until a later pass adds one
- Evolutions and Boons that modify Smite
- Solar / Umbral Damage Type work itself
