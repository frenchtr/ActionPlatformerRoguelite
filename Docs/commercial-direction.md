# Commercial Direction

**Status:** Active commercial direction. Backlog pruned and Gate 1 combat/relic stories ticketed.  
**Date:** 2026-12-04  
**Source of truth for evidence:** [`market-research-2026-12.md`](./market-research-2026-12.md)  
**Gameplay loop source of truth:** [`core-gameplay-loop.md`](./core-gameplay-loop.md)

---

## 1. Decision

Ship this project as:

**Candidate B — Action-platformer roguelite with light Soulslite combat polish.**

In plain terms:

- Keep the current loop: side-view action platformer + Hades-like run structure + Survivors-like buildcrafting.
- Keep combat aimed and timed. No autofire as the default fantasy.
- Add **one** timed defensive verb on top of dash i-frames.
- Do **not** add stamina bars, corpse runs, or Soulslike RPG stat sheets.
- Market and price the game as a premium `Action Roguelike` / `Roguelite` with Soulslite combat flavor, not as a generic `2D Platformer`.

This is a MAYA move: about a 20–30% combat upgrade on a proven Action Roguelike loop, not a 50/50 genre mashup.

---

## 2. Why this direction

### What the market research says

1. **`2D Platformer` is a weak commercial identity.** Tag economics and hit rates favor `Action Roguelike`, `Roguelite`, and `Souls-like` over platformer-first positioning.
2. **Survivors-like autofire is crowded and fatiguing.** Players want build depth *with* skill expression. Autofire is an eliminated strategic candidate for this codebase.
3. **Soulslite whitespace exists in 2D** if kept light: telegraphed defense + build drafting + readable arenas. Full Soulslike systems slow the run and fight the platformer fantasy.
4. **Existing tech already supports Candidate B.** KCC movement, attack commitment, ability cooldowns, relics/evolutions, telegraphs, bosses, rooms, shop, and meta progression are in place. Dash i-frames are already delivered.
5. **Launch risk is storefront and proof, not more systems.** Greybox Coming Soon pages, weak capsules/trailers, and half-baked Early Access are the failure modes to avoid.

### What this project should feel like

| Pillar | Direction |
| --- | --- |
| Action | Fast, readable, expressive movement and committed attacks |
| Defense | Timing and positioning; dash i-frames + one deflect/parry-style window |
| Strategy | Relic / evolution synergies that visibly break a run |
| Session | Roughly 20–40 minute successful runs |
| Controls | Scarce buttons; build depth comes from passives and evolutions |

---

## 3. Hard non-goals

Do not pursue these while Candidate B is the active commercial direction:

| Non-goal | Why |
| --- | --- |
| Stamina bars | Tax traversal and attack cadence; conflict with platforming rhythm and attack-speed builds |
| Corpse runs / Soulslike RPG allocation | Genre-stacking; dilutes Action Roguelike readability |
| Autofire as default combat | Eliminated Candidate C; throws away aimed combat and telegraph design |
| Linear metroidvania rewrite | Eliminated Candidate D; abandons run/reward systems already built |
| Meta-locking dash / wall-jump / air-jump | Review precedent: locking core defensive verbs behind grind is a known player hate |
| Multi-ability hotbar as a v1 requirement | Breaks scarce-button budget before the product is proven |
| Greybox Coming Soon / DIY capsule | HTMAG readiness gate; storefront fails before gameplay is judged |
| Half-baked Early Access by default | Steam gives one launch; EA burns `New & Trending` unless traction is already strong |

---

## 4. Product direction in detail

### 4.1 Combat

**Keep**

- Face-aimed / locked aim model chosen for v1 and held steady through playtests.
- Attack commitment via recovery, not a shared stamina pool.
- Dash cooldown + air-dash limit as movement spam control.
- Ability costs/cooldowns as the high-impact resource layer.
- Color-coded telegraphs as the primary readability system.

**Add**

- One timed defensive verb that converts existing telegraphs into mastery moments.
- Prefer attaching it to an existing verb (for example dash-strike) before inventing a new button.
- Successful defense should feel clutch and clip-able. Optional reward on success is open; required reward is not.

**Already done**

- Dash i-frames exist and remain part of the defensive kit.

### 4.2 Buildcrafting

- Relics and evolutions remain the strategic fantasy.
- At least one evolution path should become a short-form showcase: “watch me break the game.”
- Prefer upgrades/evolutions/relics over new hotkeyed actives.
- Keep v1 at one hotkeyed ability unless playtests force a rethink.

### 4.3 Movement and meta

- Core movement verbs stay available on run 1: run, jump, dash, wall-jump, air-jump.
- Meta progression should unlock variety, comfort, and build-pool content—not basic verbs required to play the game.
- Existing backlog ideas that meta-lock movement verbs conflict with this direction and should be resolved against this doc before implementation.

### 4.4 Scope for proof

Align commercial proof with the existing vertical slice intent:

1. One character
2. One weapon + one ability + dash-strike
3. Small relic pool and a few evolutions
4. Horde / elite / shop + one boss
5. Death → meta currency → limited permanent upgrades
6. Readable flat arenas first

Expand content only after combat feel and commercial readability clear the gates below.

---

## 5. Commercial gates

These are validation gates, not a backlog dump. Use them to decide what to build next and when to spend on art/marketing.

### Gate 1 — Combat feel

Prove Candidate B mechanically.

- Dash i-frames + one timed defensive verb are playable.
- Aim model and button budget are locked for the test.
- Genre-familiar players describe combat as responsive and telegraphs as fair.
- Players should not be asking for autofire or stamina as the “missing” system.

### Gate 2 — Storefront readability

Do not launch Coming Soon on greybox alone.

- Settled dark-fairytale art direction
- Three visually distinct biome looks
- Professional capsule + title treatment
- Gameplay in the first 5 seconds of trailer
- Screenshots that show combat **and** relic/evolution drafting UI
- Positioning leads with Action Roguelike / Roguelite / Soulslite combat polish, not `2D Platformer`

### Gate 3 — Demo conversion

Ship one strong demo. Skip a separate prologue app.

- One region / act
- Subset of relics and evolutions
- Accessible default difficulty; harder mode after clear or equivalent
- Controller + keyboard/mouse support
- End on a next-region teaser + wishlist CTA
- Measure median playtime and wishlist outcomes against the HTMAG bars in the market research doc

### Gate 4 — Launch mode and cost lock

- Gather real contractor quotes for art, audio, capsule, trailer, and localization.
- Default to a tightly scoped **1.0** release.
- Use Early Access only if pre-launch traction already supports a credible Month-1 review floor.
- Keep the game fully offline. No always-online DRM.
- Plan localization for high-value languages (CJK + EFIGS) as a revenue path, sequenced after English demo proof.

---

## 6. Positioning and packaging rules

### Steam identity

Lead with:

- Action Roguelike
- Roguelite
- Soulslite / Souls-like combat flavor
- Hack and Slash / buildcraft depth

Do not lead with:

- Generic 2D platformer
- “Pixel dude with a sword”
- Greybox screenshots as the storefront

### Clip hooks

Candidate B needs both:

1. A clutch telegraph dodge/deflect
2. A screen-readable evolution / synergy break

If either is missing, marketing will under-sell the opportunity.

### Price band

Research supports a premium indie band around `$17.99–$19.99` for EA-like commercial packages, or about `$24.99` for a full polished 1.0. Exact price remains open until content and trailer quality are locked.

---

## 7. Implications for the current backlog

Gate 1 combat and relic direction is now reflected in Jira. Prefer small stories that clear one gate outcome at a time.

### Active Gate 1 tickets

| Ticket | Role |
| --- | --- |
| `APR-135` | Timed parry against telegraphs (no stamina) |
| `APR-136` | Owner story for rule-changing relic offerings |
| `APR-85` / `APR-86` / `APR-84` / `APR-137` | First rule-changing relic batch |
| `APR-59` | Deeper combat epic rewritten around timed defense |
| Hitstop / light screen shake / controller menus | Keep; support feel and demo readiness |

### Relic design principle

Each relic should fundamentally change how the player thinks about the game in some way. Prefer rule, trade, and constraint changes over raw number bonuses. Later expansion: `APR-33`.

### Removed as conflicting

| Former direction | Tickets | Why removed |
| --- | --- | --- |
| Meta-lock dash / wall-jump / air-jump | `APR-87`–`APR-91` | Core verbs stay unlocked on run 1 |
| Multi-ability hotbar | `APR-57`, `APR-92`–`APR-96` | Breaks scarce-button lock before Candidate B is proven |
| Autofire / heat / mid-run weapons bundle | `APR-37` | Autofire is out of the default combat fantasy |
| Replace dash with dive attack | `APR-104` | Undermines dash i-frames; replaced by damaging-dash relic |
| Pure range / cooldown / mana number offerings | `APR-80`–`APR-83` | Stat sticks are not the Grow Power fantasy |

### Still later / secondary

- Room / spawn / encounter / boss content expansion: useful after Gates 1–2
- Release 3–4 story-map expansions: do not inflate pre-validation scope
- `APR-60` intelligent run director: remains deferred

---

## 8. Open questions

Leave these open until playtests or storefront work force a decision:

1. Exact deflect input: dash-strike window, dedicated input, or another existing verb
2. Whether successful deflect grants a reward (mana, dash reset, counter hit)
3. Final aim model: facing-only vs stick aim vs vertical tilts
4. Exact wishlist floor for preferred 1.0 launch vs EA exception
5. Which evolution becomes the first showcase clip
6. Which three biome identities ship for Coming Soon
7. Contractor shortlist and real quote ranges
8. First-pass localization set ownership

---

## 9. How to use this doc

1. Treat this as the commercial north star until replaced by a later decision.
2. Use [`market-research-2026-12.md`](./market-research-2026-12.md) for evidence and numbers.
3. Use [`core-gameplay-loop.md`](./core-gameplay-loop.md) for loop and control-budget constraints.
4. Do not create a large ticket dump from this doc in one pass.
5. When ready to implement, create the smallest set of stories that clear the next unmet gate.
