---
name: whitebox-level-room
description: >-
  Whiteboxes or revises a side-view encounter room or arena for this Action
  Platformer Roguelite: ProBuilder grid shells, arena containment, and
  metrics from Docs/level-design-rules.md. Use when the user asks to block
  out, greybox, whitebox, layout, or build a horde/elite/boss/shop/event/
  traversal room, arena, or level geometry; or when placing ProBuilder
  floors, walls, ceilings, gates, or lofts.
---

# Whitebox a level room

Build playable collision and routes first. Art comes later.

Hard invariants also live in the always-applied
`.cursor/rules/level-design.mdc` rule. Obey that rule. Full metrics,
principles, and process live in `Docs/level-design-rules.md` — **read that
doc before editing geometry**.

## Before you build

Write three lines (in the reply or a short note in the scene):

1. **Experience goal** — player should [learn / feel / do] …
2. **Encounter type** — horde / elite / boss / shop / event / traversal
3. **Restrictions** — containment, no heavy verticality, wall-jump teach, etc.

Pull sizes from `Docs/level-design-rules.md` (player metrics, building metrics, arena containment). Do not guess jump heights or arena ceilings.

## Whitebox checklist

```
Room progress:
- [ ] Brief (goal / type / restrictions)
- [ ] Grid-snapped ProBuilder shell (1×1×1 multiples)
- [ ] Default ProBuilder URP material only
- [ ] Corners sealed — every wall–floor and wall–ceiling junction is solid (no missing 1×1 cells / L-notches)
- [ ] Combat containment if horde/elite/boss (walls + ceiling ≥4, prefer 6)
- [ ] Camera clear — nothing walls off the side-view of the play plane
- [ ] Door/gate apertures only as intentional exits
- [ ] Optional loft under ceiling (no roof escape)
- [ ] Named areas (Gate, Pit, Loft, Alcove, …)
- [ ] Play Mode: movement + escape attempts (jump / wall-jump / dash) + Game-view readability
```

## Construction rules

| Do | Don’t |
| --- | --- |
| Unity grid, whole-unit snaps | Organic caves as default combat mesh |
| `1×1×1` floors, walls, ceilings, boxes | Sub-`4` open-top arena rims |
| Solid wall–floor / wall–ceiling corners | Missing corner cells or stepped L-notches |
| Default ProBuilder URP material | Final materials / unique tint per room in blockout |
| Thin, consistent Z depth for side-view | Deep Z playgrounds that fight the camera |
| Play plane fully visible to the camera | Foreground walls / slabs that wall off the view |
| Flat arena first; 1–2 bands max when needed | Vertical gauntlet every room |
| Measure against the metrics gym / doc tables | Ledges that look reachable but sit above jump apex |

### Combat arenas

- Enclosed volume: walls + ceiling.
- Height floor→ceiling: **min `4`, prefer `6`**.
- Seal every outer corner of the shell; skybox must not show through wall–floor or wall–ceiling junctions.
- Test that jump and wall-jump cannot clear the rim or climb onto the roof.

### Room types (spatial job)

| Type | Shell notes |
| --- | --- |
| Horde | Enclosed; flat; wide enough to kite; optional loft under ceiling |
| Elite | Same containment; tighter/authored; one landmark mass |
| Boss | Same containment; unique massing OK if still grid-snapped |
| Shop / event | Quieter footprint; obvious non-combat; not an open arena |
| Traversal | Vertical OK; keep rewards/exits readable; still prefer grid multiples |

## Playtest before art

In Play Mode (or ask for a pad check):

1. Traverse enter → fight space → exit without softlock.
2. Attempt escape: full jump, air jump, wall-jump chains, dash into corners.
3. Confirm camera still frames the playable band and that no mesh walls off the view of player, enemies, or telegraphs.
4. Only then consider art pass — art must preserve locked collision, sightlines, and camera clarity.

## When not to use

- Pure systems/UI work with no space layout.
- Final environment art pass with metrics already locked (use the doc’s art-pass constraints; don’t relaunch a full whitebox unless collision changes).

## References

| What | Where |
| --- | --- |
| Full level design rules | `Docs/level-design-rules.md` |
| Gameplay / room fantasy | `Docs/core-gameplay-loop.md` |
| Always-on invariants | `.cursor/rules/level-design.mdc` |
