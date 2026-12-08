# Aim Indicators V2

Show players where attacks, throws, dashes, shots, and movement skills will go. The package includes seven ready-made shapes: cone, line, reflected line, parabolic arc, target, curved/boomerang, and a path shaped with Unity AnimationCurves.

## Start with the documentation

- Open [Documentation.html](Documentation.html) for the searchable interactive guide with light/dark themes, copy buttons, and zoomable screenshots.
- Open [Documentation.pdf](Documentation.pdf) for the matching paginated offline edition.

Both files are written for first-time users. They include one continuous setup-and-demo walkthrough, screenshots of gameplay and the custom Inspectors, plain-language explanations for every setting, complete runtime C# scripts, all seven indicator types, combinations, 2D/3D collision, URP decals, performance guidance, API reference, and troubleshooting.

If this is your first time using the asset, follow **Set up the asset and make your first cone** from beginning to end. You do not need a prefab or an `IndicatorController` when using the runtime factory.

The `Demo/Examples` folder includes attachable scripts for creating/replacing indicators, controlling scene-authored indicators, enemy aiming, and an arc with a landing marker. The guide includes the same source code and instructions for UI buttons and sliders.

## Open the included demo

Use a Unity 6 URP project with Universal RP 17 and Unity UI installed. An Asset Store import into Assets does not install dependencies from the included `package.json`. The demo uses the built-in input API; choose **Input Manager (Old)** or **Both** under **Player → Active Input Handling**.

The main demo is available immediately—no sample import is required. In the Project window, expand **Assets → WalldoffStudios → AimIndicatorsV2 → Demo**, then double-click **Demo**. With the demo open, run **Tools → Walldoff Studios → Aim Indicators V2 → Setup Asset → Configure Obstacles Layer**. This creates the required `Obstacles` layer when missing and repairs demo obstacles and missing masks in loaded scenes. Run the URP decal setup command described below as well if the project's renderer has not yet been configured. A UPM installation instead appears under **Packages → Aim Indicators V2**; copy a registry-installed demo into Assets before editing it.

## Inspector performance guidance

Every visible field in the `IndicatorSettings` inspector includes a relative **MIN / LOW / MED / HIGH / V.HIGH** cost badge and a tuning-direction marker. Hover a field or badge for a setting-specific explanation. The summary below the settings estimates CPU, physics, and rendering load for one active indicator, reports query/projector drivers, and ranks practical reductions. This is guidance rather than measured frame time; verify representative scenes and concurrent indicator counts with the Unity Profiler and Frame Debugger.

Collision badges account for the query count, backend, enabled features, and update interval. An interval of zero means every frame; a lightweight every-frame query is not automatically rated Very High. Always Display changes how long the indicator stays active, not the estimated cost of one active frame. The inspector supports Undo and refreshes all selected same-type indicators in Play Mode.

## Indicator combinations

Reusable combinations are represented by `IndicatorCombinationConfig` and can be stored as an `IndicatorCombinationAsset`, JSON/TXT, or created entirely in code. Create a drag-and-drop asset with **Create → WalldoffStudios → AimIndicatorsV2 → Indicator Combination**, then edit its serialized configuration in the normal Inspector. Each node stores its concrete type/settings, local transform, initial active/visible/fill state, and one of three attachment modes: combination root, another indicator's origin, or another indicator's live endpoint.

> **3.0 migration:** the visual Indicator Combination Builder window was retired. Existing combination assets, JSON/TXT files, spawners, and runtime APIs remain compatible; continue authoring through the normal Inspector or code.

Live end attachments follow collision-shortened lines/cones, reflected paths, parabolic landing points, curved paths, and custom splines. Enable `alignWithEndDirection` to start from the parent's final tangent, then use the child node's local rotation for an independent next-stage direction. Call `config.Validate()` before saving or spawning hand-authored data.

Textures and materials referenced by portable configs should live under a `Resources` folder or be resolved by a custom `IIndicatorCombinationAssetResolver`. JSON can also carry a manually populated Base64 PNG snapshot in `IndicatorAssetReference.embeddedPngBase64`; materials are never embedded. Leaving a material reference empty uses the package runtime defaults.

### Spawn a combination without writing code

Add **Indicator Combination Spawner** to a GameObject and assign either an `IndicatorCombinationAsset` or a JSON/TXT `TextAsset`. Enable **Spawn On Start**, or connect its `Spawn`, `Show`, `Hide`, `ToggleVisible`, `AnimateFill`, and `UpdateAim` methods to buttons and other UnityEvents.

### Spawn a saved combination from code

```csharp
public IndicatorCombinationAsset grenadeAim;

private IndicatorCombinationInstance combination;

private void Awake()
{
    combination = IndicatorCombinationFactory.Create(transform, grenadeAim);
    combination.Show();
}

private void UpdateAim(Vector2 input)
{
    combination.UpdateAim(input); // updates the arc and every live end attachment
}
```

JSON and TextAssets use the same one-line API:

```csharp
IndicatorCombinationInstance fromJson =
    IndicatorCombinationFactory.CreateFromJson(transform, downloadedJson);

IndicatorCombinationInstance fromTextAsset =
    IndicatorCombinationFactory.Create(transform, exportedTextAsset);
```

Combinations can also be assembled fluently in code:

```csharp
IndicatorCombinationConfig config = IndicatorCombinationConfig.Create("Grenade Aim");
IndicatorNodeConfig arc = config.AddIndicator(IndicatorType.PARABOLIC, "Arc")
    .WithRange(24f)
    .WithColor(Color.cyan);
IndicatorNodeConfig landing = config.AddAtEnd(
    IndicatorType.TARGET,
    arc,
    "Landing Spot",
    alignDirection: false);
landing.settings.radialSize = 4f;

IndicatorCombinationInstance spawned = transform.CreateIndicatorCombination(config);
```

Paths can be chained exactly the same way; each child rotation is relative to the live parent endpoint/tangent:

```csharp
IndicatorNodeConfig line = config.AddIndicator(IndicatorType.LINE, "First");
IndicatorNodeConfig bounce = config.AddAtEnd(IndicatorType.LINE_BOUNCE, line, "Bounce");
bounce.localRotation = Quaternion.Euler(0f, 35f, 0f);
IndicatorNodeConfig nextArc = config.AddAtEnd(IndicatorType.PARABOLIC, bounce, "Arc");
nextArc.localRotation = Quaternion.Euler(0f, -55f, 0f);
```

`IndicatorCombinationConfig.ToJson()` and `FromJson()` provide portable serialization. `IndicatorCombinationInstance` is an `IIndicatorCollection` with id-based typed lookup and batch visibility, aim, fill, activation, attachment-refresh, and despawn controls. Pass an `IIndicatorCombinationAssetResolver` to the factory when a project uses Addressables, asset bundles, or another asset-loading policy instead of `Resources` / embedded texture data.

## Create an indicator from code

No prefab, `IndicatorController`, or pre-existing components are required. Pass any parent transform and the factory creates, configures, parents, initializes, and activates the complete indicator:

```csharp
IIndicator indicator = IndicatorFactory.CreateIndicator(
    character.transform,
    IndicatorType.CONE);
indicator.ToggleAim(true);
```

With partial settings overrides:

```csharp
using UnityEngine;
using WalldoffStudios.AimIndicatorsV2;

public class PlayerAim : MonoBehaviour
{
    private ConeIndicator cone;

    private void Awake()
    {
        cone = IndicatorFactory.CreateCone(
            transform,
            new IndicatorOptions
            {
                Range = 18f,
                FOV = 75f,
                MainColor = Color.cyan,
                UseHitDetection = true,
                ObstacleMask = LayerMask.GetMask("Obstacles"),
            });

        cone.ToggleAim(true);
    }
}
```

The same API can be called through the parent transform:

```csharp
IIndicator line = character.transform.CreateIndicator(
    IndicatorType.LINE,
    new IndicatorOptions { Range = 25f, MeshWidth = 2f });
```

Or use a typed helper:

```csharp
ConeIndicator cone = IndicatorFactory.CreateCone(parent, options);
LineIndicator line = IndicatorFactory.CreateLine(parent, options);
LineBounceIndicator bounce = IndicatorFactory.CreateLineBounce(parent, new IndicatorOptions
{
    Range = 30f,       // total distance across every segment
    MaxBounces = 3,    // zero stops at the first impact without reflecting
});
ParabolicIndicator arc = IndicatorFactory.CreateParabolic(parent, options);
TargetIndicator target = IndicatorFactory.CreateTarget(parent, options);
CurvedIndicator boomerang = IndicatorFactory.CreateCurved(parent, new IndicatorOptions
{
    Range = 18f,
    ArcDegrees = 360f, // 360 = a full ring; lower values make a shorter bend
    CurveDirection = CurvedIndicatorDirection.RIGHT,
    Ovalness = 0.7f,
    Thickness = 2f,
    UseHitDetection = true,
    CurvedHitResolution = 48, // exactly 48 centerline segment casts per solve
});

CustomIndicator spline = IndicatorFactory.CreateCustom(parent, new IndicatorOptions
{
    Range = 24f,
    // Curve time is normalized from 0 to 1. AnimationCurve key tangents provide
    // cubic Hermite interpolation, so they directly control the spline shape.
    SplineForwardCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f),
    SplineLateralCurve = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.5f, 1f),
        new Keyframe(1f, 0f)),
    SplineHeightCurve = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.5f, 1f),
        new Keyframe(1f, 0f)),
    SplineLateralScale = 6f,
    SplineHeightScale = 10f,
    SplinePoints = 80,          // visual smoothness only
    SplineHitResolution = 32,  // exactly 32 casts per collision solve
    UseHitDetection = true,
});
```

A code-created parabolic indicator automatically receives its required endpoint target. It can also resolve a landing point below the player's elevation instead of leaving the arc and attached target floating:

```csharp
ParabolicIndicator arc = IndicatorFactory.CreateParabolic(transform, new IndicatorOptions
{
    Range = 24f,                         // nominal horizontal landing range
    ExtendToGround = true,
    GroundMask = LayerMask.GetMask("Walkable"),
    GroundProbeDistance = 60f,           // search below the nominal endpoint
    MaxTotalRange = 45f,                 // indicator-local empty-air safety radius
    GroundCheckResolution = 48,          // fallback trajectory collision segments
});
```

The lower-ground solve first looks directly below the nominal landing point. If there is no surface there, the same ballistic path continues downward until it hits `GroundMask` or reaches `MaxTotalRange`; `GroundHitDetected`, `ResolvedDistance`, `TryGetGroundHit`, and `RefreshPath()` expose/control the result. The path is solved in indicator-local coordinates and transformed exactly once, so lateral targets and rotated/non-uniformly-scaled hierarchies end exactly at `EndPointWorld`. In 2D, every trajectory point lies in local XY with Z equal to zero. Endpoint rotation follows the rendered final tangent. Ground extension uses 3D physics and is optional, so existing trajectories retain their authored behavior.

`LineIndicator.Offset` is a setback only after a collider is actually detected. With no 2D, flat-3D, or surface-following hit, `HitDistance` stays exactly equal to `Range` in explicit and automatic updates. Line and cone ranges remain indicator-local: collision casts transform those distances into world space and convert physical hit distances back before updating local mesh/shader geometry, so scaled hierarchies stop at the collider rather than scaling a hit twice.

`LineBounceIndicator` uses one total `Range` budget across every reflected segment, supports 2D and 3D physics, and builds one continuous miter-clamped ribbon. Sharp collider edges are resolved spatially: flat faces retain their exact normal, while an ambiguous corner normal turns continuously across the feature instead of alternating between adjacent faces. Automatic updates ignore solved-point movement at or below `MinDistanceForUpdate` and smooth every accepted trajectory change—including retracting segments and bounce-count transitions—with `LerpTime`; explicit `RefreshPath()` calls remain immediate. `LerpTime` is a factor, so lower values are smoother while `1` updates immediately. A code-created curved indicator starts at its transform origin (the bottom of the ellipse), then sweeps left or right in the local XZ plane (or XY plane when `Is2D` is enabled). `Range` is the lateral radius, `Ovalness = 1` is a circle, `ArcDegrees = 360` is a complete ring, and `Thickness` controls the strip width. `CurvedPoints` controls visual smoothness independently from `CurvedHitResolution`. Like the bounce path, automatic curved collision updates ignore world-space path movement at or below `MinDistanceForUpdate` and interpolate accepted extensions, retractions, and hit-state transitions with `LerpTime`; `RefreshPath()` remains immediate.

`CustomIndicator` samples three Unity `AnimationCurve`s. Forward values are multiplied by `Range`, lateral values by `SplineLateralScale`, and 3D height values by `SplineHeightScale`; a 2D custom path uses local XY and ignores height. `SplinePoints`, `SplineHitResolution`, `TimeBetweenRaycasts`, and `SplineDecalResolution` independently balance visual quality, collision accuracy, update frequency, and decal cost. `RefreshPath()` applies curves edited in place at runtime. Default shared materials are included in `Resources`, so all seven types work in player builds without an editor-created material. Supply `IndicatorOptions.Material` to use your own shader/material.

## Terrain-conforming URP decals

Every built-in indicator can use a true `DecalProjector` with one creation option:

```csharp
ConeIndicator cone = IndicatorFactory.CreateCone(
    transform,
    new IndicatorOptions
    {
        UseDecal = true,
        Range = 18f,
        FOV = 70f,
        ObstacleMask = LayerMask.GetMask("Obstacles"),
    });

LineIndicator line = IndicatorFactory.CreateLine(
    transform,
    new IndicatorOptions { UseDecal = true });

LineBounceIndicator bounce = IndicatorFactory.CreateLineBounce(
    transform,
    new IndicatorOptions { UseDecal = true, MaxBounces = 3 });

TargetIndicator target = IndicatorFactory.CreateTarget(
    transform,
    new IndicatorOptions { UseDecal = true, RadialSize = 6f });

ParabolicIndicator arc = IndicatorFactory.CreateParabolic(
    transform,
    new IndicatorOptions { UseDecal = true });

CurvedIndicator curved = IndicatorFactory.CreateCurved(
    transform,
    new IndicatorOptions { UseDecal = true, ArcDegrees = 180f });

CustomIndicator spline = IndicatorFactory.CreateCustom(
    transform,
    new IndicatorOptions
    {
        UseDecal = true,
        SplineDecalResolution = 24,
    });
```

The projected result follows opaque uneven floors, ramps, and stair treads inside the projection volume. The default receiver-angle fade rejects near-vertical faces so narrow artwork is not stretched down stair risers or box sides. Collision retraction is immediate (only expansion is smoothed), so a rotating cone or line does not visibly trail through a newly encountered obstacle. Defaults are usable as-is; optional tuning is available when a level has larger height differences:

```csharp
new IndicatorOptions
{
    UseDecal = true,
    DecalProjectionDepth = 10f, // total volume, centered around the origin
    DecalDrawDistance = 80f,
    DecalFadeStart = 0.85f,
    DecalAngleFadeStart = 35f,
    DecalAngleFadeEnd = 45f,
}
```

### Keep decals off obstacle tops

Receiver-angle fading rejects vertical sides, but a horizontal obstacle top has the same angle as horizontal ground. Use URP rendering layers to distinguish them. The package setup command enables **Use Rendering Layers** on the Decal Renderer Feature, and every indicator exposes the mask through `DecalRenderingLayerMask`:

```csharp
const uint aimReceiver = 1u << 1;

groundRenderer.renderingLayerMask |= aimReceiver; // keep its normal light bits too
obstacleRenderer.renderingLayerMask &= ~aimReceiver;

ConeIndicator cone = IndicatorFactory.CreateCone(
    transform,
    new IndicatorOptions
    {
        UseDecal = true,
        DecalRenderingLayerMask = aimReceiver,
    });
```

Only Renderers sharing at least one bit with the projector receive its decal. The demo configures its generated terrain and child obstacles automatically. A different project can choose any free rendering-layer bit from **Renderer → Rendering Layer Mask** and the matching **Receiver rendering layers** field in `IndicatorSettings`.

### Surface-following hit detection

A decal bends visually over terrain, but a conventional physics ray still travels through one flat plane. Enable sampled surface following when hills could place an obstacle above or below that plane:

```csharp
new IndicatorOptions
{
    UseDecal = true,
    UseHitDetection = true,
    ObstacleMask = LayerMask.GetMask("Obstacles"),
    FollowSurface = true,
    SurfaceMask = LayerMask.GetMask("Walkable"),
    SurfaceProbeDistance = 8f,  // search this far above and below each sample
    SurfaceSampleDistance = 1f,
    SurfaceRayOffset = 0.08f,   // keep casts just above the ground
}
```

`ConeIndicator`, `LineIndicator`, `LineBounceIndicator`, `CurvedIndicator`, and `CustomIndicator` support this 3D mode. Walkable layers shape the collision path but do not block it, so keep `SurfaceMask` separate from `ObstacleMask`. Smaller sample spacing follows sharper undulations more accurately but performs more surface probes. The original batched flat casts remain the default and are still used when `FollowSurface` is disabled.

### One-time URP renderer setup

Every `UniversalRendererData` used by a decal camera needs URP's **Decal Renderer Feature**. Run:

**Tools → Walldoff Studios → Aim Indicators V2 → Setup Asset → Configure URP Decals (DBuffer Quality)**

The command safely adds a missing feature, enables rendering-layer receiver filtering, and selects **DBuffer** with Albedo-only surface data. Base-color indicators are composed during opaque rendering, inherit receiver lighting/shadows, and avoid the detached emission-overlay look. The demo project's PC and Mobile renderer assets use this default.

For a profiled tile-based mobile target where DBuffer's depth-normal prepass is too expensive, choose the explicitly named **Configure URP Decals (Screen Space Mobile Fallback)** command. Screen Space is faster on affected GPUs but renders after opaque geometry and has the corresponding overlay-quality trade-off.

### Decal restrictions

- All seven built-in types support decals. A line-bounce decal pools one narrow projector per solved segment; curved decals render an analytic elliptical strip; parabolic and custom spline decals render top-down terrain footprints. Custom splines pool at most `SplineDecalResolution` narrow projectors.
- Custom `IndicatorBase` subclasses may also use decal mode when they supply a valid URP decal material and configure their projector footprint.
- `UseDecal = true` is 3D-only. Combining it with `Is2D = true` throws a clear `NotSupportedException`.
- URP decals affect opaque receiving surfaces, not transparent materials or the URP 2D Renderer.
- Cone, line, line-bounce, curved, and custom-spline hit detection use `ObstacleMask`. Exclude walkable terrain from that mask. To make collision paths follow hills as well as the projected visual, enable `FollowSurface` and put walkable layers in the separate `SurfaceMask`.
- A custom `IndicatorOptions.Material` used in decal mode must target **URP Decal**. The package creates an owned material instance because `DecalProjector` has no custom `MaterialPropertyBlock`; this keeps per-indicator color, fill, texture, and cone hit data independent. Its configured `_MainTex` artwork is retained when `MainTexture` is unset, and artwork assigned through `SetTexture` survives mesh/decal backend switches.
- Keep projection volumes and draw distances as small as the level allows. Cone projectors use a tight forward rectangle up to 180° and only switch to a centered square for wider fields of view.
- The default `DecalAngleFadeStart` / `DecalAngleFadeEnd` keeps slopes and treads clean while fading near-vertical side faces. Raise the values toward `180` only when projecting onto walls is intentional; steep top-down projection can stretch narrow texels along those faces.
- Angle fade cannot distinguish flat ground from a flat obstacle top. Give intended receivers and `DecalRenderingLayerMask` a shared URP rendering-layer bit, and omit that bit from obstacles.

`UseDecal` can also be changed later with `ApplyOptions`; the component validates the complete prospective 2D/backend/material state before committing, then switches backend and rebuilds only the resources that backend needs. The current fill amount transfers in both directions. A rejected request leaves the name, transform, settings, materials, backend, property block, visibility, and cone collision caches unchanged. Runtime `Raycasts`, `ParabolicPoints`, and `CurvedPoints` increases—including repeated shrink/grow cycles—remain safe because mesh shader arrays reserve their full supported capacity without clearing other per-renderer values. `AlwaysDisplayIndicator = true` is a hard visibility override: later `ToggleAim(false)` calls cannot hide the indicator, making it suitable for debugging.

### Defaults and partial overrides

Every value in `IndicatorOptions` is optional. Unset values keep the defaults declared by `IndicatorSettings`. Nullable values are intentional: setting `UseHitDetection = false` is distinguishable from not setting it at all.

```csharp
// Uses every package default except these two values.
var target = IndicatorFactory.CreateTarget(
    transform,
    new IndicatorOptions
    {
        RadialSize = 6f,
        AlwaysDisplayIndicator = true,
    });

// A short left-sweeping boomerang bend.
var curved = IndicatorFactory.CreateCurved(
    transform,
    new IndicatorOptions
    {
        Range = 12f,
        ArcDegrees = 110f,
        CurveDirection = CurvedIndicatorDirection.LEFT,
        Ovalness = 0.5f,
        Thickness = 1.5f,
    });
```

Creation returns an already initialized indicator; it can be used immediately in the same method. To reconfigure one later, apply another partial options struct:

```csharp
cone.ApplyOptions(new IndicatorOptions
{
    Range = 30f,
    MainColor = Color.red,
    Raycasts = 60,
});
```

## Interfaces and customization

Code can depend on small capability interfaces instead of concrete classes:

- `IIndicator` — lifecycle, transform, settings, visibility, and options
- `IFillableIndicator` — fill amount and fill animation
- `IAimDirectionIndicator` — aim-vector input (implemented by parabolic indicators)
- `IFieldOfViewIndicator` — runtime FOV changes (implemented by cone indicators)
- `IIndicatorEndPointProvider` — live path-end pose used by chained combinations
- `IIndicatorFactory` — injectable creation policy
- `IIndicatorMaterialProvider` — injectable default mesh-material lookup
- `IIndicatorCombinationAssetResolver` — optional texture/material lookup for portable configs
- `IIndicatorCombinationAssetResolutionPolicy` — optionally prefer resolved authoring assets over embedded texture snapshots
- `IIndicatorDecalMaterialProvider` — optional decal-material extension for custom providers
- `IIndicatorCollection` — optional grouping/registration contract

Replace the global factory for pooling or dependency injection:

```csharp
IndicatorFactory.SetCurrent(myPooledIndicatorFactory);
```

The package restores the default factory whenever Unity initializes the runtime subsystem, including Fast Enter Play Mode sessions without a domain reload. Call `SetCurrent` from your own runtime initialization method when a custom factory must be installed for every Play session.

`IndicatorType.CUSTOM` now creates the built-in AnimationCurve path through the enum factory, and `IndicatorFactory.CreateCustom(...)` is its typed helper. Projects can still derive unrelated components from `IndicatorBase` and create them through the generic factory. Such subclasses also report `IndicatorType.CUSTOM` and normally supply their own material:

```csharp
MyIndicator custom = IndicatorFactory.CreateIndicator<MyIndicator>(
    parent,
    new IndicatorOptions { Material = myMaterial });
```

`IndicatorBase.Initialize()` and `OnInitialize()` provide deterministic, idempotent initialization, so custom indicators work both when scene-authored and when created at runtime. Required `IndicatorSettings`, `MeshRenderer`, and `MeshFilter` references are composed once: the default factory passes them through `InjectDependencies(...)`, while scene-authored indicators wire their same-object components during Unity setup. Custom factories that initialize an inactive object before `Awake` can call the same injection method. Runtime methods then use those established references directly rather than repeatedly searching or initializing.

## Optional IndicatorController

`IndicatorController` is retained as an optional batch-operation collection for backwards compatibility. It is no longer a required parent. Registered indicators may live anywhere:

```csharp
var indicator = IndicatorFactory.CreateLine(character.transform);
indicatorController.RegisterIndicator(indicator);
indicatorController.ToggleAim(true); // batch operation
```

The controller initializes all registered indicators at `Start` (or before the first rendering batch operation), including inactive GameObjects and disabled components. Their active/enabled state is preserved, and later registrations are initialized immediately once the controller is ready. Stage `SetWorldSpace(...)` before those operations when using scene-authored 2D indicators.

The controller also has `CreateIndicator(...)` helpers that create and register in one call. `CreateCombination(configOrAsset)` recreates and registers an entire authored combination, so all existing controller batch methods work immediately. Its inspector only removes registered indicators and no longer deletes unrelated child objects.

## Scene/inspector setup

For scene-authored indicators, add an `IndicatorController` to any object and use **Add indicator**, or add an indicator component and its required components directly. The existing controller workflow remains compatible. Run **Setup Asset → Configure Obstacles Layer** once per project to create the standard layer; the command also assigns colliders below `Obstacles` hierarchy objects and fills empty `ObstacleMask` values in loaded scenes. Explicit non-empty custom masks are preserved.

Create an optional texture library via **Create → WalldoffStudios → AimIndicatorsV2 → Indicator Visuals**.

## Runtime API highlights

```csharp
indicator.ToggleAim(true);
indicator.ApplyOptions(new IndicatorOptions { MainColor = Color.yellow });

indicatorController.UpdateIndicatorAim(aimDirection);
indicatorController.SetConeFOV(140f);
indicatorController.ShotIndicator();
```

## Technical highlights

- URP `DecalProjector` backend for all seven terrain-conforming indicator types
- Lit base-color decal Shader Graph with DBuffer, Screen Space, and GBuffer projector passes
- Tight mobile-friendly projection volumes and a compact cone hit-length lookup texture
- Multithreaded cone/parabolic topology generation with the C# Job System
- Optional sampled surface-following collision over hills and undulating walkable meshes
- Batched `RaycastCommand` hit detection for cone, line, line-bounce, curved, and custom spline indicators in 3D when flat-path mode is used
- One shared exact-N sampled-path collision implementation for curved and custom spline indicators
- Sequential 2D/3D reflection bundles with a total-range budget and pooled segment decals
- Exactly-N curved and custom-spline collision sampling independent of rendered point count
- Three-axis AnimationCurve spline authoring with independent mesh, raycast, update-rate, and decal detail controls
- Shader-side cone directions, allowing FOV changes without mesh rebuilds
- Smoothed cone obstacle-hit lengths
- Scale-safe, lateral-target-aware parabolic arcs with stable texture density and true local-XY 2D paths
- Elliptical curved paths with stable texture density and shader-driven vertex updates
- Built-in input system only; no dependency on `com.unity.inputsystem`
