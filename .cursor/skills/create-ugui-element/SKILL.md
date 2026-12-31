---
name: create-ugui-element
description: >-
  Creates Unity UGUI HUD/widget elements using this project's Passive View MVP
  pattern (composition root, presenter, view interface, view MonoBehaviour,
  colocated prefab). Use when adding or scaffolding a new UGUI element, HUD
  widget, bar, meter, indicator, or when the user mentions HealthBar-style UI,
  UGUI MVP, or UI presenters.
---

# Create UGUI element

Build reactive UGUI widgets the way `Assets/Runtime/Presentation/Vitals/HealthBar/` is built.
Do not collapse the pattern into a single MonoBehaviour unless the element has
no domain/signal binding (see When not to use).

Canonical reference: [health-bar.md](health-bar.md).

## Architecture

Four types per element `{Name}`:

| Type | Kind | Owns |
| --- | --- | --- |
| `{Name}` | `MonoBehaviour` composition root | Serialized deps, constructs presenter in `Awake`, `Dispose` in `OnDestroy` |
| `{Name}Presenter` | Plain C# class | Signal subscribe/unsubscribe, entity filtering, domain → view calls |
| `I{Name}View` | Interface | Presentation API only (`AnimateTo`, `SetTo`, `Show`, …) |
| `{Name}View` | `MonoBehaviour`, implements `I{Name}View` | Serialized UGUI refs, tweens, visual state; no domain types |

Data flow: **domain signals → presenter → view → UGUI**.

## Placement

```
Assets/Runtime/Presentation/UI/<Area>/<Name>/ (scripts) and `Assets/Runtime/Content/UI/<Area>/<Name>/` (prefabs)
  {Name}.cs
  {Name}Presenter.cs
  I{Name}View.cs
  {Name}View.cs
  {Name}.prefab
```

- HUD widgets: `Assets/Runtime/Presentation/UI/HUD/<Name>/`
- Other UI areas: `Assets/Runtime/Presentation/UI/<Area>/<Name>/ (scripts) and `Assets/Runtime/Content/UI/<Area>/<Name>/` (prefabs)`
- Namespace mirrors path, e.g. `…Runtime.UI.HUD.ManaBar`
- Prefab lives next to the scripts. Wire view child refs and composition deps in the inspector.
- Follow project file-placement rules (one runtime assembly; feature editor/tests co-located with asmrefs if needed).

## Responsibilities

### Composition root (`{Name}`)

- `[SerializeField]` concrete deps: view, `ScriptableSignalBus`, domain entity/behaviour as needed.
- `Awake`: `new {Name}Presenter(...)` then `Initialize()`.
- `OnDestroy`: `presenter.Dispose()`.
- No presentation logic. No signal handlers.

### Presenter

- Constructor-inject `I{Name}View`, `ISignalBus`, and any domain handle (prefer interfaces like `IHasHealth`).
- `Initialize` / `Dispose` pair for every subscription.
- Filter bus signals by target entity before updating UI.
- Map domain state to view methods (`GetPercentage()` → `AnimateTo` / `SetTo`).
- No `MonoBehaviour`. No `UnityEngine.UI`. No tween calls.

### View interface

- Methods describe visual outcomes, not domain events.
- Prefer value types the view can render (`float` percentage, `string` label, `bool` visible).
- Keep domain signal types out of the interface.

### View

- `[SerializeField]` Images / Graphics / RectTransforms / `TweenSettings`.
- Implement animated vs immediate updates when both matter (`AnimateTo` vs `SetTo`).
- Clamp/normalize display values in the view.
- Stop tweens on `OnDisable` (and before snap updates).
- Use **PrimeTween** for UGUI motion (`Tween.UIFillAmount`, etc.).
- No knowledge of Health, signals, or entities.

## Style

Match existing HealthBar code:

- Always qualify instance members with `this.`
- `[SerializeField] private` fields; no public serialized fields
- Explicit `Initialize` / `Dispose` on presenters (not `IDisposable` unless already used nearby)
- Prefer signal-driven updates over `Update` polling

## Workflow

```
UGUI element progress:
- [ ] Name + area folder under Assets/Runtime/Presentation/UI/
- [ ] I{Name}View API
- [ ] {Name}View + UGUI hierarchy / prefab
- [ ] {Name}Presenter (signals + entity filter)
- [ ] {Name} composition root
- [ ] Prefab wiring + parent HUD/canvas placement
```

1. Define the view API from what the player should see change.
2. Implement the view against real UGUI children; keep motion settings serialized.
3. Implement the presenter against existing domain signals; add signals only if the domain lacks them.
4. Add the thin composition root and prefab.
5. Instance under the appropriate parent (`HUD.prefab` for HUD widgets) and assign entity / signal bus refs.

## Prefab notes

- Root GameObject holds `{Name}` + `{Name}View` (and Canvas/Scaler/Raycaster only if the element is a standalone canvas root).
- Visual layers are child Graphics; fill bars typically use `Image.Type = Filled`.
- Composition root references the sibling/same-object view component, not individual images.
- Scene/prefab instance assigns runtime deps (`entity`, `signalBus`).

## When not to use

Skip MVP for pure input/visual mirrors with no domain binding — e.g.
`OnScreenControlsVisualizer` may stay a single MonoBehaviour.

If the user asks for “a HealthBar-style” element, use this skill even if the
visual is not a bar.
