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
  - Do not reuse this swish pack for `Player Dash` — dash uses Dustyroom `DM-CGS-39`

## Dustyroom — Casual Game Sounds

- Author: Dustyroom
- URL: https://dustyroom.com/free-casual-game-sounds/
- License: CC0 1.0
- Files used:
  - `DM-CGS-39.wav` → Player Dash, via `Assets/Runtime/Audio/Containers/Player Dash.asset`

## OpenGameArt — Air Whoosh

- Author: pyranostudios
- URL: https://opengameart.org/content/air-whoosh
- License: CC0 1.0
- Files used:
  - `whoosh2_0.wav` (short envelopes + light blend under procedural body/air layers) → `Player/dash_whoosh_01.ogg`, `Player/dash_whoosh_02.ogg`
  - Those oggs are no longer bound. Player Dash plays Dustyroom `DM-CGS-39` from the Audio Random Container.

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

## Edoardo Gigante — SwordSoundPack

- Author: Edoardo Gigante
- URL: https://assetstore.unity.com/packages/audio/sound-fx/weapons/swordsoundpack-177824
- License: Standard Unity Asset Store EULA (extension asset, not CC0)
- Files stay in `Assets/ThirdParty/SwordSoundPack/`. Weapon cues reference them from Audio Random Containers under `Assets/Runtime/Audio/Containers/`. Do not copy these WAVs into `Clips/` or describe them as CC0.
- Grouping (each take is in one container only):
  - `SWORD_05`, `18`, `19`, `24` → Player Swing (blade whoosh)
  - `SWORD_06`, `10`, `22`, `23` → Player Dash Swing (longer, slightly brighter)
  - `SWORD_15`, `16`, `21`, `27` → Impact Slash (enemy active blade; brighter than the player whoosh)
  - `SWORD_09`, `12`, `17`, `20` → Enemy Telegraph (quieter, lower windup)
  - `SWORD_01`, `03`, `08` → Player Parry (bright blade-on-blade)
  - `SWORD_04`, `07`, `25` → Player Timed Block
  - `SWORD_02`, `13`, `14` → Player Block (darker, shorter)
  - `SWORD_11`, `26`, `28` → Player Riposte
- Containers are Manual trigger, Random playback, with pitch and volume scatter and last-take avoidance. Player dash stays on the separate air-whoosh family.

## Unity Asset Store — Free Deadly Kombat

- Product: Free Deadly Kombat (Asset Store product 228835)
- License: Standard Unity Asset Store EULA (extension asset, not CC0)
- Files stay in `Assets/ThirdParty/Deadly Kombat Free version/`. Hit cues reference them from Audio Random Containers under `Assets/Runtime/Audio/Containers/`. Do not copy these WAVs into `Clips/` or describe them as CC0.
- `body_hit_small_11`, `20`, `23`, `79` → Hit Confirm and Player Hurt (same four takes on both cues)

## Known weak spots (replace later by swapping clips / containers)

- Landed hits use the Deadly Kombat small body impacts on Hit Confirm and Player Hurt, layered with the blade whoosh. Riposte is still the sword-pack connect.
- Player dash is Dustyroom `DM-CGS-39.wav` on `Containers/Player Dash.asset` (pitch ±120 cents, volume ±2 dB). `dash_whoosh_01/02` are no longer bound.
- Ability cast is a procedural force-blast family (`ability_cast_01/02`); further Travis polish can still swap takes in place.
- `impact_slash_01/02` were byte-identical to old player blade takes and are no longer bound. Enemy melee is the sword pack.
- Player hurt is a body impact, not a vocal.
- Boss sting uses a filtered impact bell until a better CC0 sting is chosen.
- Encounter Music TEMP is quieted Battle Theme A; swap for the final combat bed when sourced.
- Boss Music TEMP is quieted Determined Pursuit (Emma_MA); swap for a shorter authored epic boss underscore when sourced.
- Hub Music is At Home - Orchestral (Wolfgang_); Calm Music is Shop Theme / Buy Something! (CleytonKauffman).
- Ambience beds (`hub_bed`, `shop_bed`, dungeon/boss) stay separate from Music-bus loops; do not re-copy ambience onto Music filenames.
- Beds are filled with OGA CC0 loops; replace boss/ghostly preview with a tighter authored loop when available.

## Authoring note

`SoundCue` keeps a primary `resource` plus optional `variants` clip pool. `AudioService`
picks among those takes with last-take avoidance when `resource` is a single `AudioClip`.
Weapon cues (swing, dash swing, enemy slash, telegraph, block, timed block, parry, riposte)
and the body-hit cues (Hit Confirm, Player Hurt) point `resource` at an `AudioRandomContainer`
and leave `variants` empty. The container type
is not publicly scriptable on Unity 6000.6.7; non-clip resources skip the code-side pool.
Player swing / dash-swing paths and enemy slash / telegraph paths must stay disjoint — see
`CombatSfxPools`. `Tools/Audio/Rebind SoundCue Resources` will not overwrite a cue that
already references a container.
