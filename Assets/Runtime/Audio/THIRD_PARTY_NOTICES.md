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
  - `battleThemeA.mp3` (volume-reduced + mild filtering) → boss Music bus loop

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
- Player hurt has no vocal; heavier punch impacts stand in.
- Boss sting uses a filtered impact bell until a better CC0 sting is chosen.
- Boss music is a quieted Battle Theme A loop; swap for a shorter authored underscore if it starts to fatigue.
- Beds are filled with OGA CC0 loops; replace boss/ghostly preview with a tighter authored loop when available.

## Authoring note

`SoundCue` assets currently reference a single `AudioClip` because `AudioRandomContainer`
is not publicly scriptable on Unity 6000.6.7. Sibling takes are kept beside the primary clip
so Random Containers can be authored in the Editor and dropped onto the cue later.
Pitch the Kenney one-shots down on that container so the arcade source reads darker.
