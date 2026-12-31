# Timeline Animation samples

## Transform

**Tools → Timeline Animation → Create Transform Tween Sample Timeline**

Creates `TransformTweenSample.playable` with position override/additive, scale, and rotation tracks. Bind each track to a `Transform`.

## UI

**Tools → Timeline Animation → Create UI Tween Sample Timeline**

Creates `UiTweenSample.playable` with:

- `CanvasGroup` alpha fade
- `RectTransform` anchored position slide
- `Graphic` color flash
- `Image` fill amount

Bind each track to the matching component on a UI panel (same GameObject can host CanvasGroup + RectTransform + Image).

## Renderer color (telegraphs)

**Tools → Timeline Animation → Create Renderer Color Sample Timeline**

Creates `RendererColorTweenSample.playable`. Bind the track to a `MeshRenderer`. Colors are applied via `MaterialPropertyBlock` `_BaseColor` without mutating the shared material.
