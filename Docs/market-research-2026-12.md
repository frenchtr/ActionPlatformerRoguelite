# Market & Opportunity Research — Action Platformer Roguelite

**Date:** 2026-12-04  
**Subject:** `TravisRFrench.ActionPlatformerRoguelite` (Unity 6 side-view action platformer roguelite)  
**Purpose:** Assess the commercial opportunity for this project as a first commercial indie studio release across all 7 opportunity-research pillars (Market Demand, Competitive Positioning, Creative Potential, Production Feasibility, Financial Viability, Strategic Value, Marketing & Discoverability), using a 3-stage evaluation approach.

> **Portfolio Note:** The Game Opportunity Research framework is designed to compare a portfolio of *distinct* candidate game ideas. Because this repository defines one project (`Docs/core-gameplay-loop.md`), Stage 1 screens **four viable strategic/positioning directions** derivable from the existing codebase (and flags unrelated studio concepts as an explicit portfolio gap unless additional pitches are supplied).

---

## Executive Summary & Final Recommendation

- **Recommended First Commercial Project:** **Candidate B — Action-Platformer Roguelite with Light Soulslite Combat Polish** (*Dead Cells* movement + *Hades* run cadence + *Survivors*-scale buildcrafting, **no autofire**, plus **one timed defensive verb**: dash i-frames / dash-strike deflect). Framed under the **MAYA principle** (Most Advanced Yet Acceptable, ~20–30% evolution on a proven `Action Roguelike` loop rather than an unfamiliar 50/50 genre mashup).
- **Why this wins:**
  1. **Escapes the `2D Platformer` trap:** Paid games tagged `2D Platformer` have an **83% rate under $5K** and a **$230–$647 median** (Games-Stats / PureGameStats); even **after filtering out hobbyists (<700 followers)**, `2D Platformer` hit 1,000+ reviews only **2.55% of the time** vs. **4.80%** for `Roguelike` (How To Market A Game, 2024–2026 reports). Positioning and pricing as a premium `$17.99–$19.99` `Action Roguelike` + `Roguelite` + `Souls-like` enters tags with **$1.3K–$4.1K medians**, **27%–40% `$100K+` hit rates in the `$10–$40` tier** (Game Market Data), and **$11.5B / $4.6B** total ecosystem scale.
  2. **Avoids the `Survivors-like` oligopoly:** Generic *Vampire Survivors* clones face severe fatigue (~400 entries in one festival; streamers cutting them; only 11% reaching 500+ reviews; top 3 games hold >75% share). Players are actively asking for **"Survivors build depth with real skill expression."**
  3. **Exploits a proven, undefended 2D whitespace without "Actraiser" bloat:** Nobody owns **2D roguelite + telegraphed deflect combat + Survivors-style evolution combos**. *Nine Sols* ($30, 800k+ sold) is a metroidvania; *Dragon Is Dead* (707 reviews, 76%) is an uneven proof-of-concept; *Dead Cells* has shallower synergy cascades. By keeping the *Hades* run structure and skipping stamina/corpse-runs, you avoid the "genre-stacking" trap that sinks first-time indies.
  4. **Maximizes existing sunk tech:** Your Unity 6 codebase already has KCC movement, modular `Ability` pipelines, `Relics`, `Evolutions`, `AttackTelegraphVisual`, 3-phase `Boss` / 2-phase `Elite` AI, `ModuleStreamer` room chaining, `Shop`, and `MetaProgression`. Adding a dash i-frame/deflect window is a small, localized extension that unlocks a high-converting Steam tag and clip-able trailer moments.
- **Commercial Launch Strategy (Updated per HTMAG Data):** Self-published **Steam release at $17.99–$19.99** (or **$24.99 at full 1.0**), followed by **Nintendo Switch / Switch 2**. **Crucial Early Access caveat (How To Market A Game):** *Steam gives you only ONE launch*—EA disqualifies you from `New & Trending` until 1.0 and games failing to earn **250+ reviews in Month 1 of EA** rarely recover. **Recommendation:** Do **not** launch EA half-baked; either **(a)** target a tight **1.0 release** (capturing the `Popular Upcoming` + `New & Trending` double-punch) once you have **≥7,000–50,000+ wishlists**, or **(b)** use EA only if pre-launch demo/Next Fest traction already clears **≥7,000–15,000+ wishlists** and content supports **250+ Month-1 reviews**. Realistic expected outcome for strong execution: **50K–180K units (~$434K–$1.56M net to dev)**; cash-bootstrap break-even is **~2,880 units** (or **~17,280 units** on a $150K full-cost micro-team budget).

---

## Part 1 — Three-Stage Portfolio Screening

### Stage 1: Screening (4 Strategic Directions from This Codebase)

| Candidate | Concept | Market Signal | Scope vs Current Code | Verdict |
|---|---|---|---|---|
| **A. Pure Action-Platformer Roguelite** | *Dead Cells* movement + *Hades* run cadence + *Survivors* build breaks; no autofire | Strong ($15–$25 indie cluster); crowds out VS fatigue | Matches `Docs/core-gameplay-loop.md` 1:1 | **Advance to Stage 2** |
| **B. Soulslite-Enhanced Action-Platformer Roguelite** | Candidate A + **1 timed defensive verb** (dash i-frames + dash-strike parry/deflect) | Unlocks `Souls-like` tag (26.6% `$100K+` hit rate, $4.1K median) + *Nine Sols*/*Dead Cells* overlap | Small extension to `DashModule` / `AttackModule`; leverages existing `AttackTelegraphVisual` | **Advance to Stage 2 (Top Pick)** |
| **C. Platformer Survivors-like (Autofire)** | Pivot combat to auto-attacking waves while platforming | Fastest top-line tag growth (9.2% CAGR), **but** 11% 500-review rate, streamer blackout, >75% top-3 oligopoly, low $5–$10 price ceiling | Throws away `AttackModule` aiming/timing & `AttackTelegraphVisual` design | **Eliminate in Screening** |
| **D. Linear Metroidvania (Non-Roguelite)** | Convert KCC + AI + rooms into handcrafted interconnected world | Strong tag ($7.2K median, 27.3% hit rate) | Throws away `Offerings`, `Relics`, `Evolutions`, `EncounterChain`, `MetaProgression`; 3–5× handcrafted level & narrative burden | **Eliminate in Screening** |

> **Gap note:** External studio game ideas outside this codebase were not provided. If the studio has non-platformer/non-roguelite pitches (e.g., Colony Sim, Roguelike Deckbuilder, Co-op Horror), run the same 7-pillar scorecard on them before final lock.

### Stage 2: Deep Evaluation — Candidate B vs Candidate A (and Weighted Scorecard)

Detailed across Sections 1–7 below, synthesized in the **Weighted Evaluation Matrix (Section 8)**.

### Stage 3: Validation Plan (Before Full Production Commit)

Defined in **Section 10** (prototype, blind playtest, 5-second GIF/capsule test, and playable demo / Steam Next Fest gates).

---

## Part 2 — Seven-Pillar Market & Opportunity Analysis

### 1. Market Demand

#### Genre Size & Growth (Observed Evidence)
| Segment / Metric | Figure | Source | Confidence |
|---|---|---|---|
| Global Roguelike market (2025) | **$1.36B** (→ $2.83B by 2034, **8.5% CAGR**) | Dataintelo (all platforms, incl. F2P/mobile) | Medium (macro estimate) |
| Global Roguelike market (2025, broader scope) | **$2.23B** (→ $4.38B by 2034, **7.8% CAGR**) | Growth Market Reports | Medium (macro estimate) |
| Steam Roguelike gross revenue (2025) | **~$400M** (+80% YoY vs 2024) | Alinea Analytics via rec0ded88 | Medium-High |
| Steam Roguelike gross revenue (2026 YTD to May 14) | **~$500M** (4.5 months beat all of 2025) | Alinea Analytics via rec0ded88 | Medium-High |
| Action Roguelites share of roguelike spend | **34%–38%** (largest sub-segment) | Dataintelo / Growth Market Reports | Medium |
| Steam `Souls-like` lifetime gross (2,993 titles) | **$11.5B** (**26.6%** clear $100K; median **$4.1K**) | PureGameStats | Medium-High |
| Steam `Roguelite` lifetime gross (14,295 titles) | **$4.6B** (**17.3%** clear $100K; median **$2.0K**) | PureGameStats | Medium-High |
| Steam `Action Roguelike` lifetime gross (10,140 titles) | **$3.0B** (**13.6%** clear $100K; median **$1.3K**) | PureGameStats | Medium-High |
| Steam `2D Platformer` lifetime gross (13,385 titles) | **$1.1B** (**7.9%** clear $100K; median **$230–$647**) | PureGameStats / Games-Stats | High |

#### Historical Trends, Survivorship Bias & Price-Tier Bifurcation (2019–2026)
- **Supply inflation ("The Slop Pipe"):** `Action Roguelike` releases surged from **111 in 2019** to **860 in 2023**, **1,200 in 2024**, **1,400 in 2025**, and **2,300 partial in 2026** (GamesBerry). Across all of Steam, total annual launches climbed from **12,304 (2022)** to **20,282 (2025)** and a projected **25,799 in 2026** (+23.7% YoY in Q1 2026, How To Market A Game). However, **63.2% of Q1 2026 releases earned 0–9 reviews** (38 zero-visibility games per 1,000-review hit, up from 26:1 in Q1 2024)—Valve smothers unmarketed shovelware before shoppers see it, while the top tier (`1,000+` reviews = **2.99%** of 2025 games, "Real Steam") actually expanded from 337 (2022) to 608 (2025).
- **Genre stability & "Real Steam" (1,000+ review) survivorship rates (How To Market A Game, 2024–2026):**
  - Steam genre rankings barely shift year-to-year (**9 of Top 10 genres in 2025 matched 2024**). `Roguelike` ranked **#6 overall in 2025 (22 hits)**, ahead of `Souls-like` (3 hits, **0.8%** overall / **3.26%** after filtering out hobbyists with `<700` followers) and `2D Platformer` (only 3 hits in 2025 = **0.18%** overall; **2.55%** even *after* filtering out `<700`-follower hobbyists; **0** pure 2D platformers in Q1 2026 top earners or June 2024 Next Fest Top 50).
  - *Crucial positioning insight:* Even serious, well-marketed `2D Platformer` projects underperform Steam's audience preferences (**674 median Next Fest wishlists** vs **2,972 Strategy** / **5,569 Simulation**). By contrast, **`Roguelike` cleared 4.80% after hobbyist filtering** because Steam shoppers love **"crafty-buildy"** replayable progression systems.
- **The price-tier rescue:** Across 1,775 recent indie `Action Roguelike` launches (12–36 months old, Game Market Data, Nov 2026):
  - All prices combined: **1 in 14 (7.1%)** hit `$100K+` in Year 1; median **$648**.
  - **$10–$20 tier:** **27 in 100 (27%)** hit `$100K+` in Year 1; median **$17,161** (beats all-genre `$10–$20` rate of 21%).
  - **$20–$40 tier:** **40 in 100 (40%)** hit `$100K+` in Year 1.
  - *Takeaway:* The genre median is dragged down by sub-`$10` hobby/survivor shovelware. Shipping a credible `$17.99–$24.99` product dramatically improves the odds.
- **Tag & aesthetic trap:** `2D Platformer` alone has **83% of games earning under $5,000** (Manalens / Games-Stats), and Zukowski's Q1 2026 report explicitly warns first-time indies against **"2D pixel-art dude-with-a-sword"** games (which players compare against multi-year AA action hits). Never market primarily as a "2D platformer" or generic sword-slasher; lead with **Action Roguelike / Roguelite / Souls-like** positioning and show **build/synergy depth UI** front and center.

#### Audience Demographics & Geography
- **Regional split (Steam):** Across Steam hits (>100K players, post-2021, GameDiscoverCo), **USA ~20.8%**, **China ~11.5%+** (often 25–35%+ for breakout roguelikes/soulslikes; e.g. >33% for *Slay the Spire 2*, though Western-styled hits like *Megabonk* skew ~40% US / ~1% China), **Russia ~5.7%**, **Germany ~5.3%**, **UK ~4.5%**, **Canada ~3.8%**, **Brazil ~3.0%**, **France ~2.6%**, **Poland ~2.4%**.
- **APAC demand:** Dataintelo reports APAC represents **51.1%** of total global roguelike spend (driven heavily by mobile/mini-programs), and VGI reports APAC buyers accounted for **81%–97%** of recent Steam `Souls-like` unit volume surges. **Localization (Simplified Chinese, Japanese, Korean) is a direct revenue multiplier, not optional polish.**
- **Portable/Controller enthusiast skew:** Steam Deck owners (~4–7M units) are **0.7% of Steam users but 2.75% of playtime**, concentrated in **USA (26%)**, **China (6.7%)**, **UK (5.5%)**, **Germany (4.7%)**, and over-index on **action RPGs and platformers** (GameDiscoverCo). **Nintendo Switch / Switch 2** (~5.82M early Switch 2 units) is a major secondary revenue channel for 20–40 min session action roguelites.
- **Audience overlap (PlayTracker):** *Hades* ↔ *Hollow Knight* **55%**, *Hades* ↔ *Dead Cells* **49%**. **Information gap:** Exact age/gender breakdowns for 2D action roguelites are not publicly broken out by Steamworks and remain an unvalidated assumption (inferred core: 18–38 controller-friendly PC/handheld action players).

---

### 2. Competitive Positioning (18 Direct & Adjacent Comparables — Including Failures)

#### Direct 2D Side-View Action-Platformer Roguelites (Hits, Mid-Tier, and Underperformers)

| Game (Year) | Price | Steam Reviews (% Pos) | Est. Steam Gross (Steamograph / Public) | Median Playtime | Strengths | Weaknesses / Review Sentiment & Failure Causes |
|---|---|---|---|---|---|---|
| **Dead Cells** (2018) | $24.99 | 185,519 (97%) | ~$129.8M | 13.1h | Gold-standard 2D combat feel, roll/parry, weapon variety, generous invisible mechanics (breach, OHP, rally) | High Boss Cell difficulty spikes & cell grind (17% negative theme); builds less "broken" than Survivors |
| **Skul: The Hero Slayer** (2021) | $19.99–$22.79 | 57,835 (93%) | ~$36.9M | 7.0h | Skull-swapping identity, crisp pixel art, strong console/PC reach | Unreadable particle clutter / unavoidable mob damage; repetitive bosses/layouts; 9-item cap & skewed skull RNG |
| **BlazBlue Entropy Effect** (2024) | $19.99 | 36,625–37,596 (94%) | ~$12M–$19M | 8.5h | Best-in-class flashy 2D character movesets & combo fluidity; strong APAC appeal; Unity engine | Grinding, DLC/monetization complaints, IP-assisted launch |
| **Neon Abyss** (2020) | $19.99 | 23,653 (86%) | ~$13.2M | — | Collectible pet/item chaos, readable 2D gunplay | RNG frustration, cluttered screen, sequel stumbled (Neon Abyss 2: 71.7%) |
| **Rogue Legacy 2** (2022) | $24.99 | 15,212 (91%) | ~$13.8M | — | Refined castle-vania loop, class traits, accessible house rules | Metroidvania-lite repetition, slower pacing vs Dead Cells |
| **Have a Nice Death** (2023) | $24.99 | 10,877 (86%) | ~$7.6M | 4.0h | Gorgeous 2D hand-drawn art, slick scythe combos | **Major sentiment warning:** bland, overly long mob rooms with no tension/reward; scarce healing; punishing resets feel tedious |
| **Dungreed** (2018) | $9.99 | 9,640 (93%) | ~$2.7M | 5.6h | Snappy 2D dungeon crawl, food/town loop, low price | Dated visuals, simpler platforming |
| **Astral Ascent** (2023) | $24.99 | 8,853 (95%) | ~$6.1M | — | Co-op, expressive spell/aura combos, anime pixel art | **Major sentiment warning:** 60+ min exhausting runs where trash mobs are trivial and only the final boss threatens; bloated/unreadable UI mechanics |
| **ScourgeBringer** (2020) | $16.99–$19.49 | 3,309 (86%) | ~$1.8M | 2.7h | Ultra-fast aerial melee/dash loop | Short median playtime; repetitive rooms; thin build variety |
| **The Rogue Prince of Persia** (2025) | $29.99–$39.99 | 3,088 (90%) | ~$3.5M | 3.5h | Evil Empire pedigree, fluid wall-run/parkour combat | Underwhelmed relative to Ubisoft IP & Dead Cells legacy; optimization/stability gripes |
| **30XX** (2023) | $19.99 | 2,838 (90%) | ~$2.1M | 2.6h | Mega Man X platforming + co-op + level editor | Niche retro appeal limits breakout ceiling |
| **Revita** (2022) | $16.99 | 2,451 (81%) | ~$1.2M | 1.9h | Risk/reward HP-as-currency builds, synergies | Brutal early pacing (only 60% >= 1h); twin-stick aiming friction |
| **Blade Assault** (2022) *(Struggled)* | $14.99 | 2,301 (**74%**) | ~$966K | 3.2h | Crisp cyberpunk pixel art & kinetic combat feel | **Postmortem warning:** messy bloom obscuring enemy tells, cluttered currencies, broken item procs, devs abandoned EA roadmap → review backlash |
| **Oblivion Override** (2024) | $17.49 | 2,069 (91%) | ~$1.0M | 3.2h | Ninja-bot mobility, 26+ weapons, cyber aesthetic | Modest ceiling, some optimization gripes, derivative of Dead Cells |
| **Spiritfall** (2024) | $19.99 | 2,026 (92%) | ~$1.2M | 4.3h | Platform-fighter (Smash-like) knockback & wall-splat physics | Niche combat feel; grinding/stability complaints |
| **Source of Madness** (2022) *(Flop/Mixed)* | $19.99 | 1,584 (**69% Mixed**) | Low | **42 min** (42% >=1h) | Lovecraftian aesthetic concept | **Failure case:** AI/ragdoll enemies felt sloppy & repetitive; weak combat skill; camera/UI/bugs killed retention under 1 hour |
| **GetsuFumaDen: Undying Moon** (2022) *(Underperformed)* | $24.99 | 1,146 (**77%**) | ~$802K | 4.5h | Striking Ukiyo-e art, Konami IP, deliberate melee | **Failure case:** Always-online DRM killed Steam Deck/offline play; shop crashes; weak EA traction for AA budget |
| **Trinity Fusion** (2023) *(Underperformed)* | $19.99 | 923 (85%) | ~$504K | 1.3h | Polished 2.5D visuals, 3-character multiverse fusion hook | **Failure case:** Slow grindy meta locking basic verbs (parry!), weak weapons, bullet-sponge bosses, bad ledge-grabbing in combat, harsh "+100% dmg taken" boons |
| **Dragon Is Dead** (2025) *(Underperformed)* | $19.99 | 707 (**76%**) | ~$386K | — | Dark fantasy 2D soulslite/roguelite hook | **Failure case:** Shallow/repetitive upgrades, bugs, dull levels (and damaged studio reputation from *Blade Assault*) |
| **Katanaut** (2025) *(Small indie)* | $17.99 | 561 (90%) | ~$266K | 1.5h | Solo dev, cosmic-horror metroidvania-roguelite, Acclaim publishing | Optimization & grind complaints; short median playtime (only 60% >=1h) |
| **Atomic Owl** (2025) *(Commercial Flop)* | $12.99–$19.99 | **83** (87%) | **~$30K** | — | Kickstarter-funded ($55K), synthwave pixel art, Roguelite/No-Rogue toggle | **Failure case:** Good reviews, zero Steam discoverability/clip-able hook; inconsistent VO; low traction |

*Note: All revenue figures above are directional third-party modeled estimates (Steamograph / PureGameStats / SteamData.AI), not audited developer payouts.*

#### Unmet Player Needs (Derived Directly from Negative Reviews Across Comps)
1. **Respect the player's time (20–40 min runs, meaningful trash rooms):** *Astral Ascent* (60+ min slog) and *Have a Nice Death* (boring mob rooms) prove players hate padding before the boss. Your **Horde → Horde → Elite → Shop → Horde → Boss** cadence directly fixes this if horde rooms actually threaten and pay out build fuel.
2. **Readable damage & telegraphs (zero screen-soup deaths):** *Skul* and *Blade Assault* lost players to visual clutter causing unavoidable HP loss. Your `AttackTelegraphVisual` + "readable density over chaotic screen fill" north star directly solves this.
3. **Do NOT lock core defensive verbs behind meta grind:** *Trinity Fusion* was hammered in reviews for locking **parrying** behind slow meta-progression. Keep dash, dash-strike, and parry/deflect unlocked on Run 1; use meta progression for *variety, comfort, and build pool unlocks*.
4. **True synergy cascades without stat-bloated penalties:** *Skul*'s 9-item cap frustrated build-breakers; *Trinity Fusion*'s "+100% damage taken" curses alienated players. Players crave **Survivors-style "I broke the build" evolutions** inside crisp 2D combat.
5. **No frustrating platforming collisions in combat:** *Trinity Fusion* players hated accidental ledge-grabs mid-fight; *Blade Assault* had unused wall-slides. Keep arenas **flat-first** (`Docs/level-design-rules.md`) and make wall-jump intentional, never sticky in combat.

#### Adjacent Genre & Soulslite Whitespace
- **Skills × Build Depth Matrix:** *Dead Cells* (high skill, medium builds), *Hades* (medium skill, high builds, isometric), *Vampire Survivors / Megabonk* (near-zero skill, max builds, autofire), *Brotato* (low skill, max builds, top-down), *Nine Sols* (high skill + deflect, metroidvania, zero build drafting). **Your Candidate B sits alone in High Skill + Timed Parry/Dodge + Max Build Depth in side-view.**

---

### 3. Creative Potential

- **Core Gameplay Appeal & MAYA Discipline:** Combines two high-dopamine loops rarely paired in 2D: (a) **earned mechanical mastery** (reading color-coded enemy wind-ups, spacing with dash/wall-jump, landing a dash-strike or deflect), and (b) **rule-breaking synergy discovery** (6–8+ relics stacking into weapon/ability Evolutions that visibly transform combat). Per How To Market A Game's genre-mixing analysis, **88.2% of Steam 1,000-review hits** are 20–30% **MAYA** ("Most Advanced Yet Acceptable") upgrades on an existing Steam genre rather than risky 50/50 hybrids. Keep the core loop unmistakably `Action Roguelike` (*Dead Cells* / *Hades*), using deflect/i-frames as combat polish rather than stacking full Soulslike stamina/corpse-run overhead.
- **5-Second Concept Comprehension & "Show the Build UI":** High — *if* art, VFX, and UI sell it. "A dark fairytale warrior dashes through telegraphed boss slams, parries a beam, and triggers a screen-clearing Crimson Arc evolution." Per *Tape To Tape*'s HTMAG case study, screenshots and trailers must **explicitly show the relic/evolution drafting UI and run map** so Steam shoppers read "deep roguelike buildcraft" rather than "2D pixel-art dude-with-a-sword." Without strong silhouettes and VFX contrast, greybox/generic dark-fantasy blends into *Dragon Is Dead* / *Trinity Fusion*.
- **Engagement & Replayability Ceiling:**
  - *Short-term (Session):* 20–40 min runs avoid *Astral Ascent*'s 1-hour fatigue.
  - *Mid-term (10–30 hrs):* Evolution discovery ("what happens if I combine X + Y?") + 2–3 escalating regions + 3-phase boss mastery.
  - *Long-term (30+ hrs):* Ascension/Heat modifiers (*Hades* Pact of Punishment beats *Dead Cells*' punishing Boss Cells), starter kit/weapon variants, and post-launch character additions (roster 3–5 later).
  - *Creative risk:* *Hades* retained casuals through hub relationships & evolving post-death dialogue; pure combat roguelites (*ScourgeBringer*, *Oblivion Override*) have lower median playtime (2.7–3.2 hrs) than *Hades* (16–32 hrs). Even light hub NPCs/lore beats after death significantly raise retention.

---

### 4. Production Feasibility (Grounded in Current Codebase)

*(Note: Per project scoping standards, scope is characterized by systems, assets, and complexity rather than calendar-time estimates.)*

#### Current Codebase Inventory (`Assets/Runtime`, Unity 6000.6.7f1 URP)
- **Built & Structured:**
  - `PlayerCharacter`: KCC locomotion (`MoveModule`, `JumpModule` with coyote/buffer/air-jump, `DashModule`, `AttackModule` hitbox/swipe, `GameplayInputGate`, `StarterKits`).
  - `Ability`: Modular trigger/cost/cooldown/delivery/effect pipeline + `SignatureAbilityPulse`.
  - `Relics` + `Evolutions` + `Offerings`: Data-driven `RelicDefinition` (6 assets), `EvolutionDefinition` (`Crimson Arc`, `Echo Cast`), `CompositeOfferingPool`, weapon/ability upgrade offerings.
  - `AI` / `Enemy` / `Elite` / `Boss`: Unity Behavior (`com.unity.behavior`) graphs & shared blackboard (`AICombatBlackboard`), reactive sensors, `AttackTelegraphVisual`, `TelegraphAttackScheduler`, 1-phase Horde, 2-phase Elite, 3-phase Boss with phase interrupts.
  - `Run` / `Room` / `Rooms` / `Shop` / `MetaProgression`: `ModuleStreamer`, `ChainSeamCoordinator`, `EncounterChainNavigator`, `RoomWaveDirector`, entrance/exit seals, `GoldWallet`, `ShopStockLedger`, `MetaProgressFileStore`, `Hub`, `UI` framework, `DebugConsole`, EditMode & PlayMode tests.

#### Remaining Systems & Content Needed for Commercial Launch

| Workstream | Gap to Early Access (v0.EA) | Gap to 1.0 | Complexity / Risk |
|---|---|---|---|
| **Soulslite Defensive Verb** | Add i-frames to `DashModule` + timed parry/deflect counter (e.g. on dash-strike or dedicated window) | Tuning against all enemy/boss moves | **Low–Medium** (localized to `PlayerCharacter` + `Health`) |
| **Audio & Game Feel** | **Zero audio system in `Assets/Runtime`.** Need SFX bus, hit-stop, camera shake tuning, parry chime, adaptive biome music | Full boss/biome OST + mix | **Medium** (essential for "crunch" & Steam trailer feel) |
| **Visual Art & Animation** | Currently greybox ProBuilder `.mat` placeholders. Need dark fairytale hero rig/animations, VFX Graph polish, **3 visually distinct biome kits** (required before Coming Soon page per HTMAG), UI art pass, **pro capsule art** ($500–$5,000) + **gameplay trailer** ($500–$5,000+) | Additional regions, bosses, hub life | **High (Primary Bottleneck)** — *Source of Madness* & *Atomic Owl* prove weak/inconsistent visuals or amateur store pages kill sales |
| **Content Volume (Scope)** | 2–3 starter weapons/kits, 6–8 abilities, 25–35 relics, 6–8 evolutions, 8–12 enemy types, 2–3 regions + 2–3 bosses, ~30–40 modular room shells | 4–5 weapons, 50+ relics, 12–15 evolutions, 3+ regions + final boss, Heat/Ascension mode | **High** — balancing synergy math without creating *Astral Ascent* clutter |
| **Platform & Release Ops** | Steamworks SDK (achievements, Cloud Save, Steam Input glyphs), Settings/Rebinding, Crash/Bug telemetry, Localization (EN + ZH-CN + JA + KO + EFIGS; store-page localization too) | Nintendo Switch / Switch 2 port, console cert | **Medium** (localization & controller plug-and-play critical for APAC & Steam Deck) |

#### Team & Budget Models (Unvalidated Studio Assumptions — Directional)
- **Model 1 — Lean Solo + Targeted Contractors (Bootstrapped):** Founder handles engineering, design, AI, Unity integration; contracts out **pro capsule art ($500–$5K)**, **trailer editing ($2K–$5K)**, **store-page review ($250–$2.5K)**, character rig/animations, audio/SFX, and EN→CJK/EFIGS localization. **Estimated cash outlay: ~$20K–$55K** (excludes founder living/opportunity cost).
- **Model 2 — Micro-Team / Contractor-Heavy AA-Indie Polish:** Adds dedicated 2D/2.5D artist/animator + audio designer + QA/porting support. **Estimated all-in budget: ~$120K–$250K** (comparable to small commercial indies like *Atomic Owl*'s $55K Kickstarter supplemented by publisher, or typical 2–3 person indie run).

---

### 5. Financial Viability

#### Unit Economics on Steam (Observed Rules & Fee Structure)
Using standard Steamworks deductions (Steamworks FAQ, Indiely, IndieMakerList, Immutable):
- **Assumed EA List Price:** **$19.99** (1.0 target **$24.99**).
- **Blended price reduction (seasonal/launch discounts + regional pricing):** ~25% → **$14.99** realized spend.
- **Refunds (~8.5–9.5% cross-genre median):** -$1.35 → **$13.64**.
- **VAT / Sales Tax (~10% blended included tax):** -$1.24 → **$12.40** net revenue base.
- **Valve 30% cut** (drops to 25% >$10M, 20% >$50M): -$3.72 → **~$8.68 net to developer per copy** (~43% of US list price, self-published, pre-income-tax).
- **With an indie publisher** (typical 30–50% rev share post-recoup): **~$4.34–$6.08 net to studio per copy** after recoup.
- **Steam Direct fee:** $100 (recouped at $1,000 adjusted gross).

#### Break-Even Analysis (Self-Published at $19.99 List / ~$8.68 Net/Copy)
| Studio Cost Scenario | Total Cost to Recoup | Break-Even Units | Equivalent Steam Reviews (~20–30× Boxleiter) |
|---|---|---|---|
| **Bootstrap Cash Outlay** | $25,000 | **~2,880 copies** | ~95–145 reviews |
| **Lean Solo + Opportunity Cost** | $80,000 | **~9,220 copies** | ~310–460 reviews |
| **Micro-Team / Full Production** | $150,000 | **~17,280 copies** | ~575–865 reviews |
| **Polished AA-Indie Budget** | $300,000 | **~34,560 copies** | ~1,150–1,730 reviews |

*Reality check against Steam data:* Clearing 500–1,000 reviews puts you roughly alongside *Katanaut* (561), *Dragon Is Dead* (707), or *Trinity Fusion* (923) — meaning **full micro-team budgets ($150K–$300K) barely break even on mid-low performers**, while **lean cash budgets (<$55K) break even even at ~6,300 units (~210–315 reviews)**.

#### 3-Year Commercial Scenarios (Steam + Console Upside)

| Scenario | Comparable Anchors | Units Sold | Gross Revenue (Est.) | Net to Studio (Self-Pub ~43%) | Net After $150K Budget | Probability Assessment (Unvalidated) |
|---|---|---|---|---|---|---|
| **Conservative (Low Visibility / Mixed Reception)** | *Atomic Owl* (83 rev), *Trinity Fusion* (923 rev), *Dragon Is Dead* (707 rev) | 3,000 – 18,000 | $45K – $360K | **$26K – $156K** | -$124K to +$6K | Meaningful risk (~40–50%) if art/hook/demo fail to trigger DQ or streamer interest |
| **Expected (Solid Execution / Mid-Tier Hit)** | *Oblivion Override* (2,069), *Spiritfall* (2,026), *30XX* (2,838), *Astral Ascent* (8,853) | 50,000 – 180,000 | $1.0M – $3.6M | **$434K – $1.56M** (+Switch 2 upside) | **+$284K to +$1.41M** | Target band (~35–45%) assuming strong demo, Next Fest ≥3.5k WL/wk, and 88%+ Positive |
| **Optimistic (Breakout Hit)** | *Have a Nice Death* (10.9K), *Rogue Legacy 2* (15.2K), *BlazBlue EE* (37.6K), *Skul* (57.8K) | 400,000 – 1,000,000+ | $8.0M – $22M+ | **$3.5M – $9.5M+** | **+$3.35M to +$9.35M+** | Tail outcome (~5–15%) requiring viral build-break clips + China/APAC & Switch 2 traction |

---

### 6. Strategic Value (Why This Is a Good *First* Studio Project)

1. **High Reusable Tech Equity:** Nearly every core package built in `Assets/Runtime` is genre-transferable for Game #2:
   - `Ability` (trigger/cost/delivery/effect pipeline)
   - `AI` (Unity Behavior subgraphs, shared blackboard, sensors, telegraph scheduler)
   - `PlayerCharacter` (KCC modular movement stack)
   - `Stats` / `Offerings` / `Relics` / `MetaProgression` / `Core/Signals`
   - *Next projects enabled:* A 3D/2.5D action roguelite, a co-op boss rush, or a sequel using the exact combat/build framework at a fraction of Game #1 engineering cost.
2. **Audience & Wishlist Flywheel:** Steam followers and demo players in the `Action Roguelike` + `Souls-like` cluster carry directly into a sequel or spin-off (*Hades II* and *Rogue Legacy 2* / *Slay the Spire 2* show massive sequel multipliers).
3. **Production & Launch De-Risking (1.0 vs. Early Access Trade-Off):** Shipping tight scope directly to **1.0** captures Steam's `Popular Upcoming` + `New & Trending` double-punch (*Gnomes* avoided EA for this exact reason). Per How To Market A Game, **Steam gives you only ONE launch**: Early Access disqualifies you from `New & Trending` until 1.0, publishers rarely pick up launched EA titles, and games under **250 Month-1 EA reviews** almost never break out later (~329 reviews was the minimum slow-burn baseline observed). Use EA *only* if pre-launch demo/Next Fest already validates `≥7,000–15,000` wishlists and Month-1 readiness; otherwise scope tightly for a clean 1.0 launch followed by post-launch updates/DLC.
4. **IP Potential:** "Dark fairytale fantasy" is broad enough for sequels/merch/characters without tying the studio to licensed IP royalties.

---

### 7. Marketing & Discoverability

- **Steam Tag & Visual Hierarchy:** Primary tags must lead with **Action Roguelike**, **Roguelite**, **Souls-like**, **Hack and Slash** — *not* `2D Platformer` as the storefront identity (even after filtering out `<700`-follower hobbyists, `2D Platformer` has half the hit rate of `Roguelike`). Show **build/relic/evolution UI** directly in screenshots (*Tape To Tape* lesson) so players read tactical roguelike depth immediately.
- **Coming Soon Page Readiness Gate (5 HTMAG Rules — Do Not Launch Greybox):**
  1. Single locked core genre (`Action Roguelike` / `Roguelite`).
  2. Settled art direction (not placeholder greybox).
  3. **At least 3 visually distinct environments/biomes** ready to screenshot (prevents "one-pack asset flip" dismissal).
  4. **Professionally illustrated Steam capsule + custom title lettering** ($500–$5,000; never DIY or raw in-game screenshot).
  5. **Gameplay in the first 5 seconds of the trailer** (no studio logos, no slow lore pans; $500–$5,000+).
- **How To Market A Game Steam Benchmarks (2025–2026 Studies):**

| Milestone / Metric | Bronze (`$0–$10K`) | Silver (`$10K–$249K`) | Gold (`$250K–$999K`) | Diamond (`$1M+`) |
|---|---|---|---|---|
| **Coming Soon Launch (Sep 2026)** | 23–68 WL | 79–441 WL | 134–1,575 WL | 426–4,275 WL |
| **Weekly Organic Wishlists** | 0–40 / wk | 15–120 / wk | 100–700 / wk | 300–3,000 / wk |
| **Demo Median Playtime** | 7 min | 18 min | **38 min** | **65 min** |
| **Steam Next Fest (Feb 2026)** | 0–999 WL | 1,000–6,999 WL | **7,000–9,999 WL** | **10,000+ WL** |
| **Launch Wishlists (Jun 2026)** | 5,000 WL | 8,000 WL | **50,000 WL** | **90,000 WL** |
| **Week-1 WL Conversion** | ~11.9% | ~20.5% | ~25.4% | ~27.1% |

- **Steam Algorithm & Launch Timing Rules (HTMAG):**
  - **Minimum Launch Floor (`Popular Upcoming`):** **5,500–7,000 wishlists** (~700 followers). Below this, delay *only* if current weekly velocity can clear 7,000 within 1–2 months; otherwise ship and move to the next game rather than grinding for years.
  - **`New & Trending` Threshold (1.0 only, not EA):** **~$5,000–$10,000 gross in first 24–48 hours**.
  - **Weekend Freeze Trick (*Gnomes* case study):** Steam widgets freeze Friday afternoon through Monday morning. Launch **Monday morning** if hovering around `7,000` WL to sit on `Popular Upcoming` all weekend (~1,000+ WL/day); launch **Friday afternoon** (1.0) if you have `50,000+` WL and can clear `$5K–$10K` in 48 hours to lock `New & Trending` over the weekend.
  - **"Real Steam" Inflection:** Pure developer marketing can grind ~150 reviews, while **`500–1,000+` reviews (~$150K+)** unlocks Daily Deals and algorithmic multipliers.
- **Demo & Next Fest Playbook (2026 Rules):**
  - **Skip separate "Prologues":** Steam's `Trending Free` / demo visibility changes made standalone Prologue apps unnecessary overhead (May 2026); put all effort into **one strong Demo** and enter **the last Steam Next Fest before launch**.
  - **Design like *Tape To Tape*:** Include **1 full region/act out of 3**, ~20% of relics/evolutions, **accessible default demo difficulty** (unlock hard mode after clearing once so casuals don't bounce at 16 min), KB+M + controller support, and end on a next-biome teaser + Wishlist CTA.
  - **Keep Demo Up Post-Launch?** HTMAG's Feb 2026 data shows post-launch demos had **zero effect on daily follower growth** (`10.62` vs `10.57/day`), **but raised average review scores by +5.6 points (`89.83%` vs `84.22%`)** by filtering out mismatched buyers—especially valuable for `Souls-like` titles (highest post-launch demo adoption). Keep it live unless dual-build patching slows you down.
- **Streamer & Short-Form Hook (TikTok / YouTube Shorts / Twitch):**
  - *CloverPit* and *Megabonk* proved the modern roguelike marketing loop is **"watch me break the game"** + **"watch me clutch a brutal telegraph."**
  - Candidate B gives you *both* clip types: **1) frame-tight parry/deflect clutches** against Boss Phase 3, and **2) absurd Evolution synergy explosions** in readable arenas.
- **Community & Store Hygiene:**
  - Never abandon an EA roadmap (*Blade Assault*'s 74% review collapse) and never ship always-online DRM (*GetsuFumaDen*'s Steam Deck backlash).

---

## Part 3 — Weighted Evaluation Matrix

Weights reflect the goal: *best first commercial investment for a sustainable indie studio* (balancing upside with scope discipline and risk).

| Criterion | Weight | Candidate A: Pure Action-Platformer Roguelite | Candidate B: Soulslite-Enhanced Action-Platformer Roguelite | Candidate C: Platformer Survivors-like (Autofire) | Candidate D: Linear Metroidvania |
|---|---|---|---|---|---|
| **Market Opportunity** | 20% | 8.0 (1.60) | **8.5 (1.70)** | 5.5 (1.10) *(oligopoly)* | 7.5 (1.50) |
| **Differentiation** | 20% | 8.0 (1.60) | **9.0 (1.80)** | 3.5 (0.70) *(me-too risk)* | 5.0 (1.00) |
| **Creative Potential** | 15% | 8.0 (1.20) | **8.8 (1.32)** | 6.0 (0.90) | 7.5 (1.13) |
| **Production Feasibility** | 20% | **8.2 (1.64)** | 7.8 (1.56) | 7.5 (1.50) | 4.0 (0.80) *(asset bloat)* |
| **Business / Financial Viability** | 15% | 7.5 (1.13) | **8.3 (1.25)** | 5.0 (0.75) *($5-$10 ceiling)* | 6.0 (0.90) |
| **Strategic Value** | 10% | 8.5 (0.85) | **9.0 (0.90)** | 6.0 (0.60) | 6.5 (0.65) |
| **Weighted Total (/ 10)** | **100%** | **8.02** | **8.53 (Winner)** | **5.55** | **5.98** |

---

## Part 4 — Evidence Classification, Gaps & Confidence Levels

| Category | Observed Evidence (High Confidence) | Reasonable Inferences (Medium Confidence) | Unvalidated Assumptions (Low Confidence — Must Test) |
|---|---|---|---|
| **Market & Tags** | Steam tag medians (`2D Platformer` $230–$647 vs `Action Roguelike` $1.3K / 27% `$100K+` at $10–$20 vs `Souls-like` $4.1K / 26.6%); release counts; review counts & sentiment across 18 comps | Positioning as `Action Roguelike` + `Souls-like` at $19.99 escapes the sub-$10 platformer graveyard | Whether Steam's algorithm assigns `Souls-like` early enough without 3D/stamina expectations causing "not a real soulslike" pushback |
| **Financials** | Steam 30% cut, VAT/refund sequencing, ~40–44% list-to-net developer share; Boxleiter 20–60× bands; 10.5%–24% WL conversion benchmarks | Break-even at ~2.9K copies (cash bootstrap) vs ~17.3K copies ($150K micro-team) | Actual contractor art/audio/localization quotes; studio's true fixed burn; Switch 2 devkit approval & port cost |
| **Product / Gameplay** | Existing Unity 6 modules (`Ability`, `AI`, `Relics`, `Evolutions`, `KCC`, `AttackTelegraphVisual`); *Trinity Fusion* / *Blade Assault* / *Astral Ascent* failure themes | Adding dash i-frames + 1 parry/deflect verb converts existing telegraphs into soulslite mastery without slowing 20–40 min runs | Whether players actually enjoy platforming + Survivors build depth *without* autofire, and which aim/evolution rules feel best on pad & KB+M |

---

## Part 5 — Stage 3 Validation Plan (Pre-Production Gate Checklist)

Before committing full content budget or launching Early Access, run these **4 cheap validation gates**:

1. **Gate 1 — Combat Feel & Parry Prototype Test (Internal + 10–15 Genre Players):**
   - Implement dash i-frames + 1 deflect/parry verb on `PlayerCharacter` alongside `AttackTelegraphVisual`.
   - Lock **aim model** (facing-only vs stick/vertical tilt) and **button budget** (1 vs 2 active abilities).
   - *Pass bar:* ≥75% of *Dead Cells* / *Hades* playtesters describe combat as responsive and telegraphs as fair without asking for autofire or stamina.
2. **Gate 2 — 5-Second Clip, Build-UI & 3-Biome Storefront Readiness (Before Coming Soon):**
   - Do **not** launch a greybox Steam page. Prepare settled dark-fairytale art across **3 distinct biome looks**, a **pro illustrated capsule ($500–$5K)**, and a **gameplay-in-first-5s trailer** showing both combat + relic/evolution UI.
   - Post raw 5–10s GIFs showing **(a)** a crisp parry/dash-strike counter and **(b)** a screen-warping Evolution combo.
   - *Pass bar:* Strangers immediately read the genre as a build-crafting `Action Roguelike` (not a generic "2D pixel-art sword platformer"), and Coming Soon launch hits **≥134–426 wishlists** (Gold/Diamond HTMAG launch tier).
3. **Gate 3 — Playable Vertical-Slice Demo + Final Next Fest Before Launch:**
   - Release **one strong demo** (skip separate Prologues): 1 region out of 3, ~20% of relics/evolutions, accessible default difficulty (hard mode unlocks on clear), full KB+M + controller support, ending on a Region 2 teaser + Wishlist CTA.
   - *Pass bar:* Demo median playtime reaches **≥38 minutes** (HTMAG Gold tier; Silver is 18m), and Steam Next Fest clears **≥7,000 wishlists** (Gold tier) so total pre-launch wishlists reach **`Popular Upcoming` minimum (7,000+)** or **1.0 target (50,000+)**.
4. **Gate 4 — Scope, Launch-Mode & Cost Lock (1.0 vs. Early Access):**
   - Obtain real contractor quotes for art/animation/audio/capsule/trailer/CJK+EFIGS localization and confirm cash break-even remains **≤10,000 units**.
   - **Launch gate:** Default to a tightly scoped **1.0 release** (capturing `Popular Upcoming` Monday/Friday + `New & Trending` eligibility) unless demo + Next Fest traction already indicates **≥250 Month-1 EA reviews** are reliably achievable.

---

## Sources

- **Steam Tag & Market Economics:** PureGameStats (`Action Roguelike`, `Roguelite`, `Souls-like`, `Metroidvania`, `2D Platformer`), GamesBerry (`Action Roguelike` 2019–2026 cohorts), Game Market Data (`Action Roguelike` price-tier odds, Nov 2026), Manalens / Games-Stats (`2D Platformer` 83% <$5K), SteamPageAnalyzer (median Steam game 2026; wishlist conversion benchmarks), Alinea Analytics / rec0ded88 ($400M 2025 / ~$500M May 2026), Dataintelo & Growth Market Reports (2025–2034 roguelike forecasts), Sensor Tower / VGI (*Souls-likes: From Niche to Mainstay*, Oct 2025).
- **Comparable Performance & Review Sentiment:** Steamograph CSV (5,000-row roguelike export), Nodal.gg (*Dead Cells*, *BlazBlue Entropy Effect*, *Oblivion Override*, *Have a Nice Death*, *ScourgeBringer*, *Spiritfall*, *The Rogue Prince of Persia*, *30XX*, *Revita*, *Dungreed*, *Blade Assault*, *Source of Madness*, *Foregone*, *GetsuFumaDen*, *Trinity Fusion*, *Dragon Is Dead*, *Katanaut*), SteamDB (*BlazBlue Entropy Effect*), Steam Community reviews (*Source of Madness*, *Blade Assault*, *GetsuFumaDen*, *Astral Ascent*, *Skul*), SteamStat / Rotten Tweets (*Trinity Fusion*), Reddit (`r/roguelites`, `r/ShouldIbuythisgame`), Lagback (*Atomic Owl* review & Kickstarter context).
- **How To Market A Game (Chris Zukowski, `howtomarketagame.com`):** *What the hell happened in 2025?* (Jan 2026), *2026 Q1 Games* (May 2026), *Leftover research from 2025* (Dec 2025), *Should you keep your demo up post launch?* (Feb 2026), *Benchmarks* (updated Sep 2026), *When should I post my Steam coming-soon page?* (Mar 2025), *Editorial: Maybe mixing genres is a bad idea* (Feb 2023), *What is Wishlist Velocity* (Jun 2024), *Gnomes: Tower Defense hits $367,484* (Aug 2025), *Tape To Tape case study* (May 2023), *Steam Next Fest June 2024 & Feb 2025*, *GDC 2024 Future Friends Marketing Budget*, *How To Market Your Indie Game: A 10 Step Plan* (EA 250-review warning), *The Cycle of a Hit Genre*.
- **Platform, Demographics, Discovery & Revenue Math:** GameDiscoverCo (*CloverPit* postmortem, *Bramble Royale* postmortem, Steam Deck audience report, country split for >100K Steam hits), Game-Oracle (2025 wishlist-to-sales study), Steamworks Reporting & Payments FAQ, Indiely / IndieMakerList / Immutable / Manalens (Steam gross-to-net fee & Boxleiter models), AppMagic (*Ball x Pit*), PlayTracker (*Hades*/*Dead Cells*/*Hollow Knight* overlap).
