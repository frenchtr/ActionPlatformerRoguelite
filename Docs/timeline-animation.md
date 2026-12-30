# Timeline + PrimeTween animation

Reusable world-sequence animation authored in Unity Timeline and evaluated with PrimeTween easing — without creating live PrimeTween tweens for Timeline clips.

## Concepts

**Pipeline:** Timeline clip → animation contribution → shared buffer → mixer flush → property binding → final value.

- **Timeline** owns timing, clip placement, overlap weights, scrubbing, and playback.
- **PrimeTween** supplies `Ease` curves via `Easing.Evaluate` (and optional `AnimationCurve` when `Ease.Custom`).
- Evaluation is **deterministic** from Timeline time. Seeking and reverse scrubbing do not depend on frame history.

Feature code lives in `Assets/Runtime/Infrastructure/TimelineAnimation/`.

## Available tracks

| Track | Binding | Clip channels / values |
| --- | --- | --- |
| `TransformTweenTrack` | `Transform` | Local Position, Rotation (euler), Scale |
| `CanvasGroupTweenTrack` | `CanvasGroup` | Alpha |
| `RectTransformTweenTrack` | `RectTransform` | Anchored Position, Size Delta |
| `GraphicColorTweenTrack` | `Graphic` (Image, Text, …) | Color |
| `ImageFillTweenTrack` | `Image` | Fill Amount |
| `RendererColorTweenTrack` | `Renderer` (MeshRenderer, …) | MaterialPropertyBlock color (`_BaseColor` by default) |

All clips share:

- **From / To**
- **Ease** — PrimeTween `Ease` (prefer an explicit ease; `Default` is treated as `Linear`)
- **Custom Curve** — used when Ease is `Custom`
- **Value Mode** — Absolute or Relative to the bind-time rest value
- **Blend Mode** — Override or Additive

Clip duration and blend-in/out are owned by the Timeline clip.

## Create a track

1. Select a GameObject with a `PlayableDirector` and assign a `TimelineAsset`.
2. In the Timeline window, add one of the tracks above (search by type name).
3. Bind the track to the matching component.
4. Add and configure clips.

Ordinary HUD feedback that is not Timeline-orchestrated should keep using `Tween.*` directly (ManaBar, banners, etc.).

## Blending

### Override

The clip contributes an absolute property value. Overlapping overrides are weight-averaged, then mixed toward rest by the saturated total override weight (partial weight leaves rest influence).

### Additive

The clip contributes a rest-relative delta. Additive contributions are summed (float/Vector2/Vector3/Color) or composed (Quaternion) **on top of** the override result (or rest if there are no overrides).

### Track vs property

| Level | Behavior |
| --- | --- |
| Overlapping clips on one track | Native Timeline input weights + typed blender |
| Multiple tracks → same target + property | Shared `AnimationContributionBuffer` merges all contributions via `AnimatedPropertyKind` |
| Different properties | Independent; no interaction |

Zero-weight contributions are ignored. Missing track bindings are no-ops.

### Rest values

When the PlayableGraph starts, the first evaluation captures rest values per target property. Relative and additive math use that baseline so scrubbing stays deterministic.

## Sample Timelines

In the Editor:

- **Tools → Timeline Animation → Create Transform Tween Sample Timeline**
- **Tools → Timeline Animation → Create UI Tween Sample Timeline**

Assets land under `Assets/Runtime/Content/TimelineAnimation/Samples/`. Bind tracks on a `PlayableDirector` and scrub to verify.

## Add a new animated property type

1. Add an `AnimatedPropertyKind` entry.
2. Add an `IAnimatedProperty<T>` binding (read/write).
3. Ensure a typed interpolator and `IContributionBlender<T>` exist (float / Vector2 / Vector3 / Quaternion / Color are covered).
4. Extend the contribution buffer push/flush for that type if needed.
5. Add a track/clip/mixer that evaluates into contributions — **do not** write the property from the clip behaviour.
6. Register animated serialized properties in `GatherProperties` / `IPropertyPreview` so Timeline preview restore works.

Reuse `TweenMixerUtility` for normalized time, behaviour lookup, and flush/restore.

## Ordinary PrimeTween usage

HUD feedback, door motion, and other non-orchestrated motion should keep using `Tween.*` / `Sequence` directly. This Timeline system does not replace those call sites.

## Renderer / telegraph color

`RendererColorTweenTrack` writes through a `MaterialPropertyBlock`, matching `DualLayerBoxAttackIndicator` / telegraph meshes:

- Default property: `_BaseColor` (URP Lit)
- Optionally also writes `_Color` when the material exposes it
- Material slot is configurable on the track
- Shared materials are not mutated

Preview restore relies on rest-value capture (MPB state is not a serialized Renderer field).

## Known limitations

- Transform tracks use local space only (no world-space channels yet)
- No arbitrary material float tracks or AudioSource tracks yet
- No parametric PrimeTween eases (`Easing.Overshoot` / `Bounce` / `Elastic` strength APIs)
- No clip cycles/yoyo — sequence those with Timeline clips
- `Ease.Default` maps to `Linear` (does not read `PrimeTweenManager.defaultEase`)
- Transform rotation is authored as euler angles and converted to quaternions at evaluate time
