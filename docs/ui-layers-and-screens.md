# UI Layers & Screens Framework

## Purpose

A fixed layer stack under a single `UIRoot` owns **draw order**, **input blocking**, and **navigation**. Feature widgets and screens keep the HealthBar-style View/Presenter MVP; the framework only hosts and shows/hides them.

## Hierarchy

```mermaid
flowchart TB
  UIRoot --> Background
  UIRoot --> HUD
  UIRoot --> Screens
  UIRoot --> Overlays
  UIRoot --> System
  HUD --> HealthBar
  HUD --> OnScreenControls
  Overlays --> OfferingScreen
```

| Layer | Sort (ascending) | Hosts | Raycast when empty |
| --- | --- | --- | --- |
| Background | 0 | Full-bleed backdrop / world UI chrome | Off |
| HUD | 1 | Persistent widgets (HealthBar, OnScreenControls) | On |
| Screens | 2 | One exclusive full screen | Off until a screen is shown |
| Overlays | 3 | Modal push/pop stack (Offering) | Off until stack non-empty |
| System | 4 | Loading / blockers | Off until needed |

Target tree: `UIRoot` (Canvas + CanvasScaler + GraphicRaycaster) → five `UILayer` children as stretched RectTransforms. Prefer **one root Canvas**. Collapsing nested Canvases on today’s HealthBar prefab is a follow-up migration, not a v1 requirement.

## Core types

Namespace: `TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework`  
Folder: `Assets/Runtime/Presentation/UI/Framework/`

| Type | Responsibility |
| --- | --- |
| `UIRoot` | Boots layers, owns `UIController`, optional prototype PushOverlay |
| `UILayer` | Host transform, layer id, optional GraphicRaycaster gate |
| `UIScreen` | Identity (`Id`), `PausesGameplay`, lifecycle hooks |
| `UIController` | `Show` / `Hide` / `Replace` (exclusive Screens); `PushOverlay` / `PopOverlay` (stack) |

Lifecycle on `UIScreen`: `OnWillShow` → `OnShown` → `OnWillHide` → `OnHidden`.

## Lifecycle & stack rules

- **Screens:** at most one active. `Show` hides the previous screen (if any) then shows the new one. `Replace` is an alias for that swap. `Hide` clears the active screen.
- **Overlays:** LIFO stack. Top overlay receives input. `PopOverlay` removes the top.
- **HUD:** not a stack. Widgets stay visible under overlays and (in v1) under exclusive screens.
- **Pause:** while any open overlay has `PausesGameplay == true`, `UIController` sets `Time.timeScale = 0` and restores the previous scale when none remain.
- **Input:** enable the Overlays/Screens layer raycaster only when that layer has visible content; HUD raycaster stays on for widgets.

## Widget vs Screen

| Kind | Examples | Location |
| --- | --- | --- |
| Widget | HealthBar, OnScreenControls | `Assets/Runtime/Content/UI/HUD/<Name>/ (prefabs) and `Assets/Runtime/Presentation/UI/HUD/<Name>/` (scripts)` under HUD layer |
| Overlay screen | Offering (level-up choice) | `Assets/Runtime/Content/UI/Screens/<Name>/ (prefabs) and `Assets/Runtime/Presentation/UI/Screens/<Name>/` (scripts)`, hosted on Overlays at runtime |
| Exclusive screen | Pause, Run Summary (end of run) | `Assets/Runtime/Content/UI/Screens/<Name>/ (prefabs) and `Assets/Runtime/Presentation/UI/Screens/<Name>/` (scripts)`, hosted on Screens |

Offering is an **Overlay**, not an exclusive Screen: modal, pauses gameplay, HUD remains. The window title stays "Choose an Offering". A card in that window is an Offering. Accepting a lasting card grants a **Boon** (relic, evolution, stat, weapon, ability, or max-health upgrade) that stays on the character for the run. Accepting a heal applies the instant and grants nothing. The active-icon HUD (`Assets/Runtime/Content/UI/HUD/ActiveBoons/ (prefab) and `Assets/Runtime/Presentation/UI/HUD/ActiveBoons/` (scripts)`) shows Boons taken this run, including ones granted by the shop, the starter kit, or an event without opening the window. Heals do not appear there. `PendingOfferingBadge` stays an Offering widget: it counts window choices still waiting.

### Deferred offering queue (APR-138)

`RunUiCoordinator` owns a tagged queue (`LevelUp` / `Elite` / `Boss`):

- **Level-up:** enqueue only. `PendingOfferingBadge` is a standalone HUD widget (sibling of Experience Bar, prefab at `Assets/Runtime/Content/UI/HUD/PendingOfferingBadge/`). It shows the pending level-up count and the Player/Select glyph for the device in use (the Tab key, or the gamepad View button). Clicking or pressing that binding opens the next level-up overlay and pauses gameplay. The same glyphs appear on the interact prompt, the pause Resume button, shop Leave, meta-shop Close, the offering title, each offering reroll plate, and the event-dialog hint. The reroll plate is a hint for the Secondary binding; clicking a card, or confirming it, accepts that offering. Prompt text uses the dialog ink or ember colors. The level-up button uses the same dialog option chrome as the other buttons, with an ember-deep count chip. While a level-up is waiting, it holds the ember selected look without a hover, and the button breathes: the ember chrome brightens and the button grows and shrinks from its center until the count returns to zero. The widget stays anchored to the bottom right of the screen.
- **Elite:** enqueue on room clear via `PushEliteOffering`, then open immediately when idle. If another offering is already open, it waits and drains ahead of level-ups when the open overlay closes.
- **Boss:** clearing the boss banks meta currency and ends the run. It does not enqueue an offering. `PushBossOffering` remains for the debug console.
- Opening still uses the Offering overlay (and APR-48 entrance gate when present). Pending level-up drafts carry across rooms; there is no “must draft to exit” gate.

## Folder layout

Aligned with file-placement rules (scripts in `Assets/Runtime/Presentation/UI`, prefabs in `Assets/Runtime/Content/UI`; feature folders co-locate editor/tests via `.asmref`):

```
Assets/Runtime/Presentation/UI/ (scripts) and `Assets/Runtime/Content/UI/` (prefabs)
  Framework/          UIRoot, UILayer, UIScreen, UIController
  HUD/                HealthBar, OnScreenControls (widgets)
  Screens/
    Offering/         OfferingScreen + View/Presenter + prefab + Tests/
    Pause/            PauseScreen + View/Presenter + prefab + Tests/
docs/
  ui-layers-and-screens.md
```

## Integration with Prototype

1. Replace scene `MainCanvas` with `UIRoot` prefab (keep `EventSystem`).
2. Parent HealthBar + OnScreenControls under `UIRoot/HUD`.
3. Register Offering under Overlays (inactive until `PushOverlay`).
4. Wire Offering recipient to `PlayerCharacter` `HealthBehaviour`.
5. Prototype open: debug flag / ContextMenu on `UIRoot` calls `PushOverlay(offering)` until `LevelUpSignal` exists.

## Non-goals (v1)

- UI Toolkit runtime UI
- Addressables / async screen loading
- Animation system beyond lifecycle hooks
- Per-feature asmdefs
- Collapsing HealthBar nested Canvas (backlog)

## Implementation backlog

1. Framework types (`UIRoot`, `UILayer`, `UIScreen`, `UIController`)
2. `UIRoot.prefab` with five layers
3. Prototype rewire onto `UIRoot`
4. Slim HUD to widgets only
5. Migrate Offering → Overlay `UIScreen`
6. Nested Canvas collapse for HealthBar
7. Pause exclusive screen is `Assets/Runtime/Presentation/UI/Screens/Pause/`. Game Over remains the run summary.
