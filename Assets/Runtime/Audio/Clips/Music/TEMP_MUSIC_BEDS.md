# Temporary Music Beds (APR-111 / APR-113)

These Music-bus loops are **temporary stand-ins** so combat/hub/calm/boss beds are audible
until licensed final loops land.

| Cue | Temp file | Source | Role |
| --- | --- | --- | --- |
| Encounter Music | `encounter_music.ogg` | OGA Battle Theme A (cynicmusic) — former shared boss TEMP | Horde / Elite / Gate combat bed — **keep for combat** |
| Boss Music | `boss_music.ogg` | OGA Determined Pursuit (Emma_MA) — Travis pick A / tonal-01 | Distinct epic boss bed — hard-cut on boss start |
| Calm Music | `calm_music.ogg` | copy of `Ambience/shop_bed.ogg` | Shop / Event |
| Hub Music | `hub_music.ogg` | copy of `Ambience/hub_bed.ogg` | Hub |

Encounter and Boss **must stay different clips**. Do not re-copy Battle Theme A onto `boss_music.ogg`.

## Drop-in replacement

1. Replace each ogg under `Assets/Runtime/Audio/Clips/Music/` with the final loop (keep the filename).
2. Final encounter bed → `encounter_music.ogg` (combat forward-motion feel).
3. Final boss bed → `boss_music.ogg` (epic boss-fight feel, clearly distinct from encounter).
4. Run **Tools → Audio → Rebind SoundCue Resources**.
5. Remove this file when finals are locked.
