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
  - `clothBelt.ogg` → dash whoosh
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
  - `confirmation_*.ogg` → ability cast / UI confirm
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
  - Player dash whoosh stays on Kenney clothBelt remasters — do not pull swishes into the player dash pool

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

## OpenGameArt — Boss Battle #2 (Symphonic Metal)

- Author: nene
- URL: https://opengameart.org/content/boss-battle-2-symphonic-metal
- License: CC0 1.0
- Files used:
  - Pack note: ZIP filenames are swapped; the file named `boss_battle_#2_metal_opening.wav` is the **loop**
  - That loop (volume-reduced + mild filtering) → Boss Music TEMP (`boss_music.ogg`)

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

## Known weak spots (replace later by swapping clips / containers)

- Sword whoosh is cloth + knife, not a dedicated blade whoosh.
- Player dash whoosh is a louder / lower remaster of Kenney `clothBelt`; swap for a dedicated air-displacement whoosh when available (`dash_whoosh_01/02`).
- `impact_slash_01/02` were byte-identical to player blade takes and are no longer bound; delete or replace with unique enemy steel if you want a heavier active hit than the swish pack.
- Player hurt has no vocal; heavier punch impacts stand in.
- Boss sting uses a filtered impact bell until a better CC0 sting is chosen.
- Encounter Music TEMP is quieted Battle Theme A; swap for the final combat bed when sourced.
- Boss Music TEMP is quieted Boss Battle #2 symphonic metal loop; swap for a shorter authored epic boss underscore when sourced.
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
