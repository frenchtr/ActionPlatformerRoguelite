# Third-party audio notices

All clips under `Assets/Runtime/Audio/Clips/` are CC0 1.0 (public domain dedication).
Only the mapped files below were copied; full pack archives were not committed.

## Kenney — RPG Audio

- Author: Kenney (www.kenney.nl)
- URL: https://kenney.nl/assets/rpg-audio
- License: CC0 1.0
- Files used:
  - `cloth1.ogg`, `cloth2.ogg` → player swing whoosh takes
  - `knifeSlice.ogg`, `knifeSlice2.ogg`, `drawKnife1.ogg` → swing / dash-swing blades
  - `footstep00.ogg`–`footstep02.ogg` → footsteps
  - `metalLatch.ogg` → latch
  - `handleCoins.ogg` → coin / shop foley

## Kenney — Impact Sounds

- Author: Kenney (www.kenney.nl)
- URL: https://kenney.nl/assets/impact-sounds
- License: CC0 1.0
- Files used:
  - `impactPlate_light_*.ogg` → hit confirm
  - `impactPunch_heavy_*.ogg` → player hurt (no voice available in these packs)
  - `impactSoft_heavy_*.ogg`, `impactPlate_heavy_*.ogg` → player / enemy death
  - `impactGeneric_light_*.ogg` → enemy death / heal
  - `impactSoft_medium_*.ogg` → jump / wall-jump
  - `impactWood_medium_*.ogg` → land
  - `impactWood_heavy_*.ogg`, `impactPlank_medium_*.ogg` → slam impacts
  - `impactMining_*.ogg` → charge impacts
  - `impactMetal_medium_*.ogg` → beam impact
  - `impactBell_heavy_000.ogg` → temporary boss sting stand-in
  - `footstep_concrete_*.ogg` → extra footsteps

## Kenney — Interface Sounds

- Author: Kenney (www.kenney.nl)
- URL: https://kenney.nl/assets/interface-sounds
- License: CC0 1.0
- Files used:
  - `confirmation_*.ogg` → UI confirm (ability cast no longer uses these)
  - `click_*.ogg`, `back_*.ogg`, `error_001.ogg` → UI click / back / deny
  - `open_001.ogg`, `close_001.ogg`, `maximize_001.ogg` → screen open/close / level-up
  - `glitch_001.ogg` → warp impact stand-in

## Kenney — Music Jingles

- Author: Kenney (www.kenney.nl)
- URL: https://kenney.nl/assets/music-jingles
- License: CC0 1.0
- Files used:
  - `jingles_HIT05.ogg` → room cleared
  - `jingles_HIT11.ogg` → boss started
  - `jingles_HIT00.ogg` → run death
  - `jingles_PIZZI03.ogg` → run victory

## OpenGameArt — Swishes Sound Pack

- Author: artisticdude
- URL: https://opengameart.org/content/swishes-sound-pack
- License: CC0 1.0
- Files used:
  - `swish-7.wav`, `swish-9.wav` (pitched down) → enemy telegraph slash / swipe
  - `swish-3.wav`, `swish-5.wav` → enemy melee active slash takes (`enemy_slash_01/02`)
  - Do not reuse this swish pack for `Player Dash` — dash uses a separate air-displacement family

## OpenGameArt — Air Whoosh

- Author: pyranostudios
- URL: https://opengameart.org/content/air-whoosh
- License: CC0 1.0
- Files used:
  - `whoosh2_0.wav` (short envelopes + light blend under procedural body/air layers) → `Player/dash_whoosh_01.ogg`, `Player/dash_whoosh_02.ogg`
  - Primary character is a procedural mid/low air-displacement whoosh (fast attack); organic OGA air is a texture layer only

## OpenGameArt — Stone Door

- Author: bonebrah
- URL: https://opengameart.org/content/stone-door
- License: CC0 1.0
- Files used:
  - `stone_door.ogg` → sliding-slab door open / close (close takes are reversed + pitched)

## OpenGameArt — Battle Theme A

- Author: The Cynic Project / cynicmusic
- URL: https://opengameart.org/content/battle-theme-a
- License: CC0 1.0
- Files used:
  - `battleThemeA.mp3` (volume-reduced + mild filtering) → Encounter Music TEMP (`encounter_music.ogg`)

## OpenGameArt — Determined Pursuit

- Author: Emma_MA
- URL: https://opengameart.org/content/determined-pursuit-epic-orchestra-loop
- License: CC0 1.0
- Files used:
  - Epic orchestra loop (volume-reduced + mild filtering) → Boss Music TEMP (`boss_music.ogg`)
  - Travis pick A / tonal-01 for distinct boss bed (Horde/Elite stay on Battle Theme A)

## OpenGameArt — At Home - Orchestral

- Author: Wolfgang_
- URL: https://opengameart.org/content/at-home-orchestral
- License: CC0 1.0
- Files used:
  - Orchestral loop (volume-matched + mild filtering) → Hub Music (`hub_music.ogg`)
  - Travis pick for hub Music bed (APR-113)

## OpenGameArt — Shop Theme (Buy Something!)

- Author: CleytonKauffman
- URL: https://opengameart.org/content/shop-theme
- License: CC0 1.0
- Files used:
  - Shop Theme / Buy Something! loop (volume-matched + mild filtering) → Calm Music (`calm_music.ogg`)
  - Travis pick for shop / event calm Music bed (APR-111)

## OpenGameArt — 30 CC0 SFX Loops

- Author: Independent.nu / OGA pack “30 CC0 SFX Loops”
- URL: https://opengameart.org/content/30-cc0-sfx-loops
- License: CC0 1.0
- Files used:
  - `ambient_02.ogg` → hub bed
  - `ambient_03.ogg` → shop bed

## OpenGameArt — Dripping Water / Basement Atmo

- URL: https://opengameart.org/content/dripping-water-loop
- License: CC0 1.0
- Files used:
  - `atmo.mp3` (converted to `dungeon_bed.ogg`) → dungeon / encounter bed

## OpenGameArt — Atmospheric Ghostly Loops

- URL: https://opengameart.org/content/4-atmospheric-ghostly-loops
- License: CC0 1.0
- Files used:
  - preview `at.mp3` (converted to `boss_bed.ogg`) → boss Ambience bed

## Procedural — Ability Blast (APR-140)

- Author: project procedural (no third-party sample layered)
- License: original / CC0-compatible for this repo
- Files used:
  - Synthesized low/mid force-blast + expanding shell → `Combat/ability_cast_01.ogg`, `Combat/ability_cast_02.ogg`
  - Fast attack (~0 ms to 10% peak), ~0.38–0.42 s, matched to SignaturePulse feedback (~0.35 s)
  - Replaces Kenney UI `confirmation_*` stand-in on the existing `Ability Cast` cue

## Known weak spots (replace later by swapping clips / containers)

- Sword whoosh is cloth + knife, not a dedicated blade whoosh.
- Player dash whoosh is a dedicated air-displacement family (`dash_whoosh_01/02`); further Travis polish can still swap takes in place.
- Ability cast is a procedural force-blast family (`ability_cast_01/02`); further Travis polish can still swap takes in place.
- `impact_slash_01/02` were byte-identical to player blade takes and are no longer bound; delete or replace with unique enemy steel if you want a heavier active hit than the swish pack.
- Player hurt has no vocal; heavier punch impacts stand in.
- Boss sting uses a filtered impact bell until a better CC0 sting is chosen.
- Encounter Music TEMP is quieted Battle Theme A; swap for the final combat bed when sourced.
- Boss Music TEMP is quieted Determined Pursuit (Emma_MA); swap for a shorter authored epic boss underscore when sourced.
- Hub Music is At Home - Orchestral (Wolfgang_); Calm Music is Shop Theme / Buy Something! (CleytonKauffman).
- Ambience beds (`hub_bed`, `shop_bed`, dungeon/boss) stay separate from Music-bus loops; do not re-copy ambience onto Music filenames.
- Beds are filled with OGA CC0 loops; replace boss/ghostly preview with a tighter authored loop when available.

## Authoring note

`SoundCue` keeps a primary `resource` plus optional `variants` clip pool. `AudioService`
picks among those takes with last-take avoidance when `resource` is a single `AudioClip`.
Prefer replacing the pool with an `AudioRandomContainer` on `resource` once authored in the
Editor (`AudioRandomContainer` is not publicly scriptable on Unity 6000.6.7); non-clip
resources skip the code-side pool. Player swing / dash-swing paths and enemy slash /
telegraph paths must stay disjoint — see `AudioCueBinder.PlayerSwingClipPaths` and
`EnemySlashClipPaths`. Pitch the Kenney one-shots down on an ARC so the arcade source
reads darker.
