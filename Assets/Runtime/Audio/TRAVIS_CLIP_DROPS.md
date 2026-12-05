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
| `Player/swing_blade_*.ogg` (extra takes) | `Player Swing` | Pool already has blade + 2 cloth takes. Add true blade whooshes if cloth reads too soft. |
| `Combat/enemy_slash_*.ogg` (heavier takes) | `Impact Slash` | Currently OGA swish-3/5. Optional heavier dirty steel for blind player-vs-enemy ID. |
| `Combat/impact_slash_01.ogg` / `_02.ogg` | unbound | Were duplicates of player blade takes. Safe to delete or overwrite with unique enemy content, then re-point binder if desired. |

## Landed (APR-116)

| Path | Cue(s) | Notes |
| --- | --- | --- |
| `Player/dash_whoosh_01.ogg` (+ `_02`) | `Player Dash` | Air / displacement whoosh family with ~4ms attack. Distinct from swing blade (mid/low vs HF scrape). Keep out of enemy swish pack. Optional further Travis polish can overwrite in place. |

## Landed (APR-140)

| Path | Cue(s) | Notes |
| --- | --- | --- |
| `Combat/ability_cast_01.ogg` (+ `_02`) | `Ability Cast` | Procedural force-blast / expanding-shell family for SignaturePulse. Replaces Kenney UI confirmation stand-in. Keep on existing cue + SFX bus; optional Travis polish can overwrite in place. |

## Do not share across pools

- Player: `Player/swing_*`, `Player/dash_swing_*`, `Player/dash_whoosh_*`
- Enemy: `Combat/enemy_slash_*`, `Combat/enemy_telegraph_*`

## ARC optional upgrade

When authoring Audio Random Containers in Editor, assign the ARC to the cue `resource`
and clear `variants`. Playback prefers ARC over the code-side pool.
