# Unity UI Architecture

A portable pattern for UGUI in Unity games: a fixed **layer stack** for draw order, input, and navigation; **Passive View MVP** for feature UI; and a clear split between **widgets** (persistent) and **screens** (navigated).

The goals are testable presentation logic, views that know nothing about domain types, and one place that owns “what is on screen.”

---

## 1. Big picture

```
Domain / gameplay
       │  signals, commands, queries
       ▼
Presenters (plain C#)
       │  presentation API (percentages, labels, visibility)
       ▼
Views (MonoBehaviour + UGUI)
       │
       ▼
Layer host (UIRoot → layers → widgets / screens)
```

Three concerns stay separate:

| Concern | Owns | Does not own |
| --- | --- | --- |
| **Framework** | Layers, show/hide, overlay stack, raycast gating, optional pause | Widget visuals, domain rules |
| **MVP element** | Binding one feature to UGUI | Navigation policy for the whole app |
| **Domain** | Health, inventory, run state, etc. | Images, tweens, RectTransforms |

---

## 2. Layer stack

Use **one root Canvas** (plus scaler and raycaster). Under it, fixed child layers as stretched `RectTransform`s. Sort order is sibling order (or explicit canvas sort), lowest drawn first.

```
UIRoot (Canvas + CanvasScaler + GraphicRaycaster)
├── Background   sort 0
├── HUD          sort 1
├── Screens      sort 2
├── Overlays     sort 3
└── System       sort 4
```

| Layer | Role | Typical content | Raycast when empty |
| --- | --- | --- | --- |
| **Background** | Full-bleed chrome behind play UI | Menus backdrop, dimmers owned by chrome | Off |
| **HUD** | Persistent in-run / in-session widgets | Bars, cooldowns, currency, touch controls. Ability cooldown and charge clock: [`abilities.md`](./abilities.md) | On (if widgets need hits) |
| **Screens** | At most **one** exclusive full screen | Pause, settings, inventory (exclusive mode), game over | Off until a screen is shown |
| **Overlays** | **LIFO** modal stack | Level-up pick, confirm dialog, tutorial tip | Off until stack non-empty |
| **System** | Always-on-top blockers | Loading, connection lost, soft locks | Off until needed |

### Rules

- **Screens:** exclusive. `Show` / `Replace` hides the previous screen, then shows the new one. `Hide` clears the active screen.
- **Overlays:** stack. Push attaches and shows; pop hides the top. Only the top overlay should receive modal intent (confirm, dismiss).
- **HUD:** not a stack. Widgets stay mounted; visibility is per-widget if needed. HUD usually remains visible under overlays (and often under exclusive screens unless a screen explicitly replaces the whole UI).
- **Pause:** if any visible screen/overlay opts in (`PausesGameplay`), freeze gameplay time (e.g. `Time.timeScale = 0`) and restore when none remain. Prefer flagging per screen over hard-coding screen IDs in the controller.
- **Input:** enable a layer’s `GraphicRaycaster` only when that layer has interactive content (HUD exception: often always on).

Adapt layer names freely (e.g. add `WorldSpace` or drop `Background`), but keep **one exclusive slot** and **one modal stack**—those two policies cover most games.

### Core framework types

| Type | Responsibility |
| --- | --- |
| `UIRoot` | Scene/prefab entry: registers layers, constructs `UIController`, optional app-level wiring |
| `UILayer` | Host transform + layer id + optional raycaster gate + `Attach(child)` |
| `UILayerId` | Ordered enum of layers |
| `UIScreen` | Identity, `PausesGameplay`, lifecycle hooks |
| `UIController` | `Show` / `Hide` / `Replace`, `PushOverlay` / `PopOverlay`, raycast + pause refresh |

### Screen lifecycle

```
OnWillShow → activate → OnShown
OnWillHide → deactivate → OnHidden
```

Screens should refresh content in `OnShown` (or immediately before `Show`/`PushOverlay`) and tear down transient UI state in `OnHidden`.

---

## 3. Widget vs screen

| Kind | Lifetime | Navigation | MVP? | Examples |
| --- | --- | --- | --- | --- |
| **Widget** | Persistent under HUD (or Hub chrome) | None (always parented) | Yes, if bound to domain | Health bar, mana, XP, cooldown pip |
| **Exclusive screen** | One at a time on Screens | `Show` / `Hide` / `Replace` | Yes, if it has choices/state | Pause menu, character select |
| **Overlay screen** | Stack on Overlays | `PushOverlay` / `PopOverlay` | Yes | Draft/offer picker, confirm modal |
| **Visual mirror** | Persistent | None | Optional / skip | On-screen stick that only mirrors input |

**Rule of thumb:** if the player “opens” and “closes” it, it’s a `UIScreen`. If it tracks live state while playing, it’s a HUD widget.

---

## 4. Passive View MVP (per element)

Four types per named element `{Name}`:

| Type | Kind | Owns |
| --- | --- | --- |
| `{Name}` | `MonoBehaviour` composition root | Serialized deps; constructs presenter in `Awake`; disposes in `OnDestroy` |
| `{Name}Presenter` | Plain C# | Subscribe/unsubscribe, entity filtering, domain → view mapping |
| `I{Name}View` | Interface | Presentation API only (`AnimateTo`, `SetTo`, `Show`, `Hide`, …) |
| `{Name}View` | `MonoBehaviour` implementing `I{Name}View` | UGUI refs, tweens, layout; **no domain types** |

Data flow:

```
domain signals / commands → presenter → IView → UGUI
```

User input flows the other way when needed:

```
UGUI control → view raises event / callback → presenter → domain command → (optional) close via UIController
```

### Composition root

- Serialize concrete deps: view, signal bus (or event source), domain handle.
- `Awake`: `new Presenter(...)` then `Initialize()`.
- `OnDestroy`: `Dispose()` / unsubscribe.
- No presentation logic and no signal handlers on the root.

For screens, the composition root is often the `UIScreen` subclass itself: it builds the presenter and calls into `UIController` on open/close.

### Presenter

- Constructor-inject `I{Name}View`, bus/events, and domain ports (`IHasHealth`, inventory service, etc.).
- Explicit `Initialize` / `Dispose` (or `IDisposable`) for every subscription.
- Filter bus messages by target entity when the bus is global.
- Map domain state to dumb view values (`float` fill, `string` label, DTO for a summary panel).
- No `MonoBehaviour`, no `UnityEngine.UI`, no tween calls.

### View interface

- Methods describe **visual outcomes**, not domain events (`AnimateTo(0.4f)`, not `OnDamaged(...)`).
- Prefer primitives and small presentation DTOs; keep signal/entity types out of the interface when possible.
- Expose UI intents as events/callbacks (`ReturnClicked`, `ChoiceSelected`).

### View

- Serialized Images / TMP / RectTransforms / motion settings.
- Clamp and normalize display values locally.
- Stop tweens on disable and before snap updates.
- No knowledge of health, inventories, or entities.

### When to skip MVP

Skip the four-type split for pure input/visual mirrors with **no domain binding** (e.g. highlighting on-screen controls from the Input System). A single `MonoBehaviour` is fine. As soon as domain state or navigation enters, use MVP.

---

## 5. Suggested folder layout

Portable shape (rename product namespaces as needed):

```
Assets/Runtime/Presentation/UI/ (scripts) and `Assets/Runtime/Content/UI/` (prefabs)
  Framework/                 # UIRoot, UILayer, UIScreen, UIController
  HUD/
    HealthBar/               # composition + presenter + IView + View + prefab
  Screens/
    Pause/
    Offering/
  Hub/                       # optional: hub-only chrome widgets
  OnScreenControls/          # optional non-MVP mirrors
```

Conventions:

- Prefab colocated with scripts.
- Namespace mirrors path.
- Feature editor/tests live next to the feature when the project uses co-located tests.

---

## 6. Prefab & scene wiring

1. Scene holds `EventSystem` + `UIRoot` prefab (one root Canvas).
2. Parent persistent widgets under `UIRoot/HUD`.
3. Keep screen prefabs inactive until `Show` / `PushOverlay`; controller reparents/attaches to the correct layer.
4. Assign runtime deps on instances (player entity, signal bus, services)—not buried inside view children.
5. Prefer composition root → view component references, not the root reaching into every Image.

Nested Canvases per widget are optional for batching/isolation; prefer consolidating under the root Canvas when you do not need a separate sorter.

---

## 7. Testing strategy

| Layer | How to test |
| --- | --- |
| Presenter | Edit Mode: fake `IView` + in-memory bus/domain; assert view calls and filters |
| `UIController` | Edit Mode: stub layers/screens; assert exclusive vs stack behavior and pause flags |
| View | Play Mode / manual: tweens, fill, layout; keep assertions thin |
| Domain | Untouched by UI tests |

Presenters should be the bulk of automated UI coverage because they contain branching and binding rules without Unity UI.

---

## 8. Adopting this in another Unity game

1. **Copy the framework idea**, not the feature widgets: root, five (or fewer) layers, controller with exclusive + stack APIs.
2. **Pick a signal/event style** your game already uses (ScriptableObject bus, C# events, message pipe). Presenters subscribe there.
3. **Establish one canonical widget** (your “HealthBar”) and treat it as the template for all reactive HUD.
4. **Classify every new UI** as widget, exclusive screen, overlay, or non-MVP mirror before coding.
5. **Gate raycasts and pause from the controller**, not from ad-hoc `Time.timeScale` scattered in views.
6. **Defer** Addressables/async loads, UI Toolkit, and fancy transition systems until the layer + MVP split is stable; lifecycle hooks are enough to hang transitions on later.

### Minimal viable port

- `UIRoot` + layers + `UIController`
- One HUD widget with full MVP
- One overlay `UIScreen` that pauses gameplay and pops itself on confirm

Everything else is product-specific content on the same rails.

---

## 9. Anti-patterns

- Domain types on the view (`HealthBehaviour` on a fill Image script).
- Navigation (`PushOverlay`, load scene) inside the view.
- Multiple competing Canvases each inventing their own sort/pause rules.
- Polling domain state in `Update` when a signal/event already exists.
- “God” UI manager that also tweens bars and knows item definitions.
- Collapsing presenter + view into one MonoBehaviour for anything that must be unit-tested.

---

## 10. Cheat sheet

```
Layers:     Background < HUD < Screens(1) < Overlays(stack) < System
Flow:       Domain → Presenter → IView → UGUI
Screen:     UIScreen + lifecycle; open via Controller
Widget:     composition root under HUD; no navigation API
Skip MVP:   pure visual/input mirrors only
Test:       presenters and controller in Edit Mode
```

This is the architecture to reuse across Unity titles: fixed hosting layers for policy, Passive View MVP for features, and domain kept out of UGUI scripts.
