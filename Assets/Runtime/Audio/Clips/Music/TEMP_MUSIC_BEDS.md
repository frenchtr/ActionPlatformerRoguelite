# Music Beds (APR-111 / APR-113)

Music-bus loops under `Assets/Runtime/Audio/Clips/Music/`. Encounter and Boss
**must stay different clips**.

| Cue | File | Source | Role |
| --- | --- | --- | --- |
| Encounter Music | `encounter_music.ogg` | OGA Battle Theme A (cynicmusic) — TEMP stand-in | Horde / Elite / Gate combat bed |
| Boss Music | `boss_music.ogg` | OGA Determined Pursuit (Emma_MA) — Travis pick A / tonal-01 | Distinct epic boss bed — hard-cut on boss start |
| Calm Music | `calm_music.ogg` | OGA Shop Theme / Buy Something! (CleytonKauffman) — Travis pick | Shop / Event |
| Hub Music | `hub_music.ogg` | OGA At Home - Orchestral (Wolfgang_) — Travis pick | Hub |

## Drop-in replacement

1. Replace each ogg under `Assets/Runtime/Audio/Clips/Music/` with a new loop (keep the filename).
2. Combat bed → `encounter_music.ogg` (forward-motion feel).
3. Boss bed → `boss_music.ogg` (epic fight feel, clearly distinct from encounter).
4. Run **Tools → Audio → Rebind SoundCue Resources** if GUIDs change (in-place byte replace keeps bindings).
5. Update `THIRD_PARTY_NOTICES.md` and `TRAVIS_CLIP_DROPS.md` when swapping sources.
