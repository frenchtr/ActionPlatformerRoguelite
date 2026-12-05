# Timeline + PrimeTween animation

Reusable world-sequence animation authored in Unity Timeline and evaluated with PrimeTween easing — without creating live PrimeTween tweens for Timeline clips.

## Concepts

**Pipeline:** Timeline clip → animation contribution → shared buffer → mixer flush → property binding → final value.

- **Timeline** owns timing, clip placement, overlap weights, scrubbing, and playback.
- **PrimeTween** supplies `Ease` curves via `Easing.Evaluate` (and optional `AnimationCurve` when `Ease.Custom`).
- Evaluation is **deterministic** from Timeline time. Seeking and reverse scrubbing do not depend on frame history.

Feature code lives in `Assets/Runtime/TimelineAnimation/`.

## Create a track

1. Select a GameObject with a `PlayableDirector` and assign a `TimelineAsset`.
2. In the Timeline window: **Add → Transform Tween Track** (or search for `TransformTweenTrack`).
3. Bind the track to a `Transform`.
4. Add clips on the track. Each clip configures:
   - **Channel** — Position, Rotation (euler degrees), or Scale (local space)
   - **From / To** — absolute local values, or offsets when Value Mode is Relative
   - **Ease** — PrimeTween `Ease` (prefer an explicit ease; `Default` is treated as `Linear`)
   - **Custom Curve** — used when Ease is `Custom`
   - **Value Mode** — Absolute or Relative to the bind-time rest pose
   - **Blend Mode** — Override or Additive

Clip duration and blend-in/out are owned by the Timeline clip.

## Blending

### Override

The clip contributes an absolute property value. Overlapping overrides are weight-averaged, then mixed toward rest by the saturated total override weight (partial weight leaves rest influence).

### Additive

The clip contributes a rest-relative delta. Additive contributions are summed (Vector3) or composed (Quaternion) **on top of** the override result (or rest if there are no overrides).

### Track vs property

| Level | Behavior |
| --- | --- |
| Overlapping clips on one track | Native Timeline input weights + typed blender |
| Multiple tracks → same Transform + channel | Shared `AnimationContributionBuffer` merges all contributions |
| Different channels | Independent; no interaction |

Zero-weight contributions are ignored. Missing track bindings are no-ops.

### Rest pose

When the PlayableGraph starts, the first evaluation captures the bound transform’s local position, rotation, and scale. Relative and additive math use that baseline so scrubbing stays deterministic.

## Sample Timeline

In the Editor: **Tools → Timeline Animation → Create Transform Tween Sample Timeline**.

That writes `Assets/Runtime/TimelineAnimation/Samples/TransformTweenSample.playable`. Bind each track to the same Transform and scrub to verify sequential, overlapping, additive, and multi-channel animation.

## Add a new animated property type

1. Add an `IAnimatedProperty<T>` binding (read/write).
2. Ensure a typed interpolator and `IContributionBlender<T>` exist (or reuse Vector3/Quaternion/float).
3. Extend the contribution buffer (or generalize it) with push/flush for that type.
4. Add a track/clip that evaluates into contributions — **do not** write the property from the clip behaviour.
5. Register animated serialized properties in `GatherProperties` / `IPropertyPreview` so Timeline preview restore works.

Core mixer architecture should stay contribution-based; avoid starting `Tween.*` instances from clips.

## Ordinary PrimeTween usage

HUD feedback, door motion, and other non-orchestrated motion should keep using `Tween.*` / `Sequence` directly. This Timeline system does not replace those call sites.

## Known limitations (MVP)

- Local transform space only (no world-space channels yet)
- Transform bindings only (no CanvasGroup, materials, audio, etc. yet)
- No parametric PrimeTween eases (`Easing.Overshoot` / `Bounce` / `Elastic` strength APIs)
- No clip cycles/yoyo — sequence those with Timeline clips
- `Ease.Default` maps to `Linear` (does not read `PrimeTweenManager.defaultEase`)
- Rotation is authored as euler angles and converted to quaternions at evaluate time
