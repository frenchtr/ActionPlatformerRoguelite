# Travis clip drops — combat SFX (APR-114 / 115 / 116 / 140)

Code and cue wiring for combat SFX variation is on the branch. Drop or replace these
files under `Assets/Runtime/Audio/Clips/`, then run **Tools → Audio → Rebind SoundCue Resources**.

## Music beds (APR-111 / APR-113) — keep encounter ≠ boss

See `Clips/Music/TEMP_MUSIC_BEDS.md`. Drop paths:

| Bed | Path | Current | Must not match |
| --- | --- | --- | --- |
| Combat / Horde / Elite | `Music/encounter_music.ogg` | Battle Theme A (cynicmusic) — TEMP | Boss Music |
| Epic boss fight | `Music/boss_music.ogg` | Determined Pursuit (Emma_MA) — Travis pick A | Encounter Music |
| Hub | `Music/hub_music.ogg` | At Home - Orchestral (Wolfgang_) — Travis pick | Ambience `hub_bed` |
| Shop / Event calm | `Music/calm_music.ogg` | Shop Theme / Buy Something! (CleytonKauffman) — Travis pick | Ambience `shop_bed` |

## Still wanted (content polish)

| Path | Cue(s) | Notes |
| --- | --- | --- |
| `Combat/impact_slash_01.ogg` / `_02.ogg` | unbound | Were duplicates of player blade takes. Safe to delete. Enemy melee now uses the sword pack. |

## Landed — SwordSoundPack containers

| Container | Cue | Takes |
| --- | --- | --- |
| `Containers/Player Swing.asset` | Player Swing | `SWORD_05`, `18`, `19`, `24` |
| `Containers/Player Dash Swing.asset` | Player Dash Swing | `SWORD_06`, `10`, `22`, `23` |
| `Containers/Impact Slash.asset` | Impact Slash | `SWORD_15`, `16`, `21`, `27` |
| `Containers/Enemy Telegraph.asset` | Enemy Telegraph | `SWORD_09`, `12`, `17`, `20` |
| `Containers/Player Parry.asset` | Player Parry | `SWORD_01`, `03`, `08` |
| `Containers/Player Timed Block.asset` | Player Timed Block | `SWORD_04`, `07`, `25` |
| `Containers/Player Block.asset` | Player Block | `SWORD_02`, `13`, `14` |
| `Containers/Player Riposte.asset` | Player Riposte | `SWORD_11`, `26`, `28` |

Manual trigger, random playback, pitch and volume scatter, last-take avoidance. No sword take is shared. Rebind skips these cues.

## Landed — body hits

| Container | Cue | Takes |
| --- | --- | --- |
| `Containers/Hit Confirm.asset` | Hit Confirm (player hits an enemy) | `body_hit_small_11`, `20`, `23`, `79` |
| `Containers/Player Hurt.asset` | Player Hurt (player takes a hit) | same four takes |

Deadly Kombat small body hits, shared on purpose. Manual trigger, random playback, pitch ±100 cents, volume scatter, avoid the last two takes. Rebind skips these cues.

## Landed (APR-116)

| Path | Cue(s) | Notes |
| --- | --- | --- |
| `Containers/Player Dash.asset` | `Player Dash` | Audio Random Container. One-shot manual trigger, random playback, one cycle. Clip is Dustyroom `DM-CGS-39.wav`. Pitch ±120 cents and volume ±2 dB. Do not rebind this cue onto a clip pool. |

## Landed (APR-140)

| Path | Cue(s) | Notes |
| --- | --- | --- |
| `Combat/ability_cast_01.ogg` (+ `_02`) | `Ability Cast` | Procedural force-blast / expanding-shell family for SignaturePulse. Replaces Kenney UI confirmation stand-in. Keep on existing cue + SFX bus; optional Travis polish can overwrite in place. |

## Do not share across pools

- Player blade: `SWORD_05/18/19/24`, `SWORD_06/10/22/23`, plus defense `SWORD_01/02/03/04/07/08/11/13/14/25/26/28`
- Player dash whoosh: `ThirdParty/.../DM-CGS-39.wav` (not a sword take)
- Enemy blade: `SWORD_15/16/21/27` and telegraph `SWORD_09/12/17/20`

## ARC

Weapon cues and Player Dash assign an Audio Random Container to `resource` and leave `variants` empty. Playback prefers that container over the code-side pool. `Tools → Audio → Rebind SoundCue Resources` skips a cue whose resource is already a container.
