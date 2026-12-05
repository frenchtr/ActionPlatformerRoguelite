# Temporary Music Beds (APR-111 / APR-113)

These Music-bus loops are **temporary stand-ins** so combat/hub/calm beds are audible
until licensed final loops land.

| Cue | Temp file | Source |
| --- | --- | --- |
| Encounter Music | `encounter_music.ogg` | copy of `boss_music.ogg` |
| Calm Music | `calm_music.ogg` | copy of `Ambience/shop_bed.ogg` |
| Hub Music | `hub_music.ogg` | copy of `Ambience/hub_bed.ogg` |

## Drop-in replacement

1. Replace each ogg under `Assets/Runtime/Audio/Clips/Music/` with the final loop (keep the filename).
2. Run **Tools → Audio → Rebind SoundCue Resources**.
3. Remove this file when finals are locked.
