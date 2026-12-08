# Changelog

## [Unreleased]

### Added
- Four working beginner examples for runtime creation/replacement/cleanup, existing scene indicators, enemy aiming hooks, and a parabolic landing preview.
- A single illustrated setup walkthrough, expanded Inspector and performance guidance, UI event wiring instructions, and matching HTML/PDF documentation.

### Fixed
- Cone mesh textures stay in place on obstructed rays. The shader sampled the radial texture by the unclamped length while the geometry is inset by one unit, which squashed the rings on every ray that hit something and made the inner rings look jagged.
- Curved indicators in decal mode were drawn mirrored relative to their mesh and collision path, so the visible arc could pass through the obstacle it had actually stopped at. Decal arcs now sweep to the same LEFT/RIGHT side as the mesh.
- Line Bounce keeps a constant width through reflections. Sharp bounces are drawn as separate full-width segments instead of a twisted miter, and the tip artwork (the top quarter of the texture, like `LineIndicator`) is drawn on the last `MeshWidth` units of the final segment instead of being stretched over the whole path.
- Demo movement joystick and help text are visible at first run; aiming controls are visible and the help correctly describes releasing to hide the preview.
- Performance badges now invalidate their cached estimate when shown values change, account for collision workload and interval, ignore unused settings, and refresh during Play Mode and Undo/Redo. Every-frame updates no longer imply a fixed Very High rating.
- Settings edits refresh every selected same-type runtime indicator; mixed indicator types are guarded. Scene-authored components select their correct settings before initialization, and 2D indicators cannot enable decals in the Inspector.
- Controller authoring supports Undo/Redo for add, duplicate, remove, remove-all, and type replacement. Hierarchy deletion is handled while authoring; managed runtime ownership checks remain strict. Controller-owned component references are read-only.
- Decal setup status checks the selected quality pipeline instead of unrelated renderer assets. Renderer feature setup records Undo state.
- Combination assets, instances, and endpoint anchors now have matching script filenames so Unity can persist their script references. ToggleVisible shows an unspawned combination on its first call.
- Surface queries grow saturated hit buffers before selecting a surface or obstacle, preventing arbitrary omissions in dense scenes. Direct mesh material assignment rejects incompatible decal materials.
- Internal tests and customer documentation now use the Asset Store folder layout. Removed the private registry dependency that prevented the development test project from opening.
- Controller batch operations now initialize registered inactive/disabled scene indicators before use, fixing demo aim/texture null references and parabolic mesh bounds errors without activating disabled objects. Late registrations receive the same setup.

## [3.0.0] - 2026-09-02

### Added
- Completely rebuilt beginner-first HTML and PDF documentation with a Unity glossary, click-by-click setup, complete code-only runtime tutorials, plain-language coverage of every setting, gameplay captures, and screenshots of the custom settings, controller, spawner, and performance Inspectors.
- Per-setting performance badges with explicit tuning directions (lower, raise, disable, narrow, use mesh, or simplify) and actionable cost tooltips in the `IndicatorSettings` inspector, plus a live CPU/physics/rendering estimate, ranked optimization suggestions, and dominant cost drivers.
- Configurable `DecalRenderingLayerMask` receiver filtering across settings, code options, combination JSON, inspectors, and pooled projectors.

### Changed
- `IndicatorBase.ApplyOptions` now validates the complete prospective backend/material/2D state before committing and rolls back renderer state if a later refresh fails.
- Parabolic trajectories now use one indicator-local coordinate contract: lateral targets, transformed/scaled hierarchies, exact semantic endpoints, and local-XY 2D rendering all agree.
- `CurvedIndicator` now applies `MinDistanceForUpdate` and `LerpTime` to automatic collision-path extensions, retractions, and hit-state transitions. Explicit refreshes remain immediate.
- `LineBounceIndicator` now exposes and applies `MinDistanceForUpdate` and `LerpTime` to all automatic trajectory changes, including retracting segments and bounce-count transitions. Explicit refreshes remain immediate.
- URP decal setup now enables rendering-layer filtering. Cone and line collision visuals retract immediately and only smooth while extending, removing visible obstacle-response lag.
- The demo's vertically scaled terrain caches exact collider contact points for child obstacles, keeps them slightly embedded while the terrain rises, and synchronizes changed physics transforms before indicator queries.
- Curved and custom spline indicators now share one exact-N sampled-path collision implementation, and pooled line-bounce/custom decal visibility uses one common utility.
- Required indicator components are now composed once and injected by the runtime factory (or wired once from scene components), so normal operations use established dependencies directly instead of repeatedly probing or initializing. Invalid assignments and independently destroyed owned objects now fail at the misuse rather than being silently skipped or recreated.

### Fixed
- Line and cone collision casts now convert between local render distances and world physics distances, so scaled indicator hierarchies stop exactly at obstacles instead of scaling hit distances twice.
- Failed `ApplyOptions` calls now restore cone runtime caches, hit-length arrays, raycast buffers, and lookup-texture state alongside the base settings and renderer snapshot.
- Mesh/decal backend switches now preserve the current fill amount in both directions.
- Disabling cone hit detection now resets displayed and target ray lengths to the full configured range.
- Initial factory creation now rejects decal-material overrides for mesh indicators instead of silently replacing them with a default mesh material.
- The demo's 2D rigidbody velocity now uses units per second without multiplying by the fixed timestep twice.
- Package import/domain reload no longer runs or saves the one-shot demo obstacle-layout authoring helper.
- Runtime cone, parabolic, and curved resolution increases now upload fixed-capacity shader arrays, including repeated shrink/grow cycles, without clearing colors, textures, fill, or other renderer properties.
- EditMode cone, line, reflected-line, curved, and custom spline collision solves now use and immediately dispose temporary job buffers. 2D paths avoid 3D native batches, while cone/line/reflected-line surface following avoids unused flat-path batches.
- Cone collision rays now originate in the rendered local fan and transform into world space, preserving center/side alignment through pitch, roll, rotated parents, and 2D parent rotation.
- Line collision setback is now applied only to a real 2D/3D hit; an unobstructed line remains exactly at `Range` in flat, surface-following, explicit-refresh, and automatic-update paths.
- Cone mesh bounds now track shader-displaced range changes conservatively in both 2D and 3D, including shrink/grow and FOV updates.
- Parabolic trajectory solving no longer double-applies transform scale or produces non-finite path data for unusual gravity values.
- Left/right curved decals now leave the indicator origin on the same side as their mesh and collision paths, removing the apparent start offset beside the player.
- Line-bounce reflections no longer flicker between adjacent face normals at sharp 2D/3D collider corners. Ambiguous edge normals now resolve continuously from the collider's closest feature without relying on temporal filtering.
- Terrain decals no longer project onto demo obstacle tops. All demo obstacle foundations are now baked to their lowest terrain footprint with enabled non-trigger colliders on the configured obstacle layer, eliminating visible hovering and surface-following collision misses.

### Removed
- Removed the visual `Indicator Combination Builder` editor window. Existing combination assets, JSON/TXT files, runtime APIs, live attachments, and spawners remain compatible; create/edit assets through Unity's Create menu and normal Inspector or generate configurations in code.
- Removed the one-shot `ApplyIndicatorAwareObstacleLayout` import helper after baking its corrected obstacle placement into the demo.
- Removed the legacy `Documentation.rtf`; the rebuilt `Documentation.html` and matching generated `Documentation.pdf` are now the two supported offline editions.

## [2.7.0] - 2026-08-26

### Added
- Optional lower-ground resolution for `ParabolicIndicator`. It probes below the nominal landing point, then continues the descending ballistic path when necessary so arcs and chained landing markers do not float over drops.
- `ExtendToGround`, `GroundMask`, `GroundProbeDistance`, `MaxTotalRange`, and `GroundCheckResolution` settings across `IndicatorSettings`, `IndicatorOptions`, concrete combination config v2, JSON/assets, the regular inspector, and the Combination Builder.
- Empty-air safety capping, physical-hit diagnostics (`GroundHitDetected`, `ResolvedDistance`, and `TryGetGroundHit`), explicit `RefreshPath()`, dynamic extended mesh bounds, and final ballistic tangent alignment.
- A **Multi-stage Path Chain** builder recipe plus mixed line → reflected line → parabolic chaining coverage with independently rotated child stages.

### Changed
- Combination aim updates now refresh endpoint anchors between trajectory stages, allowing deep ground-aware chains to settle in one call.
- Parabolic end attachments now optionally align to the final ballistic tangent; each child can still apply its own local rotation or disable endpoint alignment.

## [2.6.0] - 2026-08-26

### Added
- An interactive **Indicator Combination Builder** window with quick recipes, one-click type creation, hierarchy cards, origin/end attachment controls, full type-specific settings, texture/material selection, validation, and an orbitable live 3D preview.
- Live semantic end-point chaining for every built-in type. Child indicators can follow parabolic landing points, collision-truncated lines and cones, reflected line ends, curved paths, and custom spline ends; curved/spline/bounce children can optionally align to the final path direction.
- Complete versioned `IndicatorCombinationConfig`, `IndicatorNodeConfig`, and concrete `IndicatorSettingsConfig` runtime models with JSON/TXT round trips, AnimationCurve key/tangent preservation, validation, cloning, and fluent code helpers.
- `IndicatorCombinationFactory` overloads for config objects, `IndicatorCombinationAsset`, `TextAsset`, and raw JSON, plus transform/GameObject extension methods and injectable `IIndicatorCombinationAssetResolver` loading.
- `IndicatorCombinationInstance` runtime handles with id-based typed lookup, batch aim/visibility/fill/activation methods, attachment refresh, and despawning.
- A no-code `IndicatorCombinationSpawner` component whose methods can be connected directly to UnityEvents.
- Portable texture export: artwork is embedded as an exact PNG snapshot with filtering/wrap settings; editor GUIDs and Resources paths are retained as authoring/fallback references.
- Builder import from an existing `IndicatorController` or selected indicator hierarchy, reusable `.asset` configs, direct scene creation with Undo, custom inspectors, controller integration, and EditMode coverage.

### Changed
- Every `IndicatorBase` now implements `IIndicatorEndPointProvider`, with dynamic endpoint overrides for all path types.

## [2.5.0] - 2026-08-26

### Added
- A built-in `CustomIndicator` for three-axis `AnimationCurve` spline paths. `SplinePoints`, `SplineHitResolution`, update frequency, and `SplineDecalResolution` can be tuned independently for visual quality, collision accuracy, and runtime cost.
- `IndicatorFactory.CreateCustom(...)` and direct `IndicatorType.CUSTOM` creation, while retaining generic factory support for third-party custom `IndicatorBase` subclasses.
- Batched exactly-N 3D spline collision casts, 2D path sampling, path-space hit setback, runtime curve replacement/refresh, and pooled segmented decal footprints.
- Offline RTF documentation with a numbered setup guide, table of contents, troubleshooting, and script reference.
- Terrain decal backends for curved and parabolic indicators, giving every built-in indicator the same projection controls.
- `LINE_BOUNCE = 6` with total-range 2D/3D reflections, wide ray bundles, a continuous miter-clamped ribbon, runtime `MaxBounces`, and pooled per-segment decal projectors.
- Curved-path collision truncation with exactly `CurvedHitResolution` casts per solve, independent from `CurvedPoints` visual smoothness.
- Configurable decal receiver-angle fading and explicit DBuffer-quality / Screen Space-mobile setup commands.
- A **Setup Asset → Configure Obstacles Layer** command that creates the missing project layer and repairs unassigned obstacle objects and empty masks in loaded scenes.
- Demo examples for angled multi-bounce walls, a thin curved-path obstacle, and opaque ramp/stair/elevated decal receivers outside the obstacle mask.
- Optional `FollowSurface` collision paths for cone, line, line-bounce, and curved indicators, with separate walkable-layer probes and configurable sampling/offset controls.
- A demo terrain shader that derives subtle warm/cool slope tinting from world-space mesh normals so hill direction and undulation read clearly.

### Changed
- Tagged every mesh indicator shader explicitly for the Universal Render Pipeline.
- Reset the active factory and one-time runtime warnings during subsystem registration so Fast Enter Play Mode sessions never inherit stale static state.
- Moved the main demo scene, artwork, and materials into the package's visible `Demo` folder so they are available immediately without a Package Manager sample import.
- The controller inspector now uses package-owned default materials instead of creating `Assets/AimIndicatorsV2/Materials` in consuming projects.
- Removed the cone edge-rendering setting, edge texture, shader variant, and associated API.
- The default decal setup now uses Albedo-only DBuffer rendering; the Shader Graph affects Base Color/Alpha with angle fading instead of requiring an emissive-forward pass.
- Transparent mesh fallbacks use normal depth testing and disable depth writes by default.
- Terrain decal defaults now fade near-vertical receiver faces while preserving ramps and stair treads.
- The demo cone and line now sample the uneven ground profile for obstacle collision instead of casting through a fixed horizontal plane.

### Fixed
- `AlwaysDisplayIndicator` is now a hard visibility override for mesh, single-projector, and pooled-projector indicators.
- Decal mode now projects the indicator's configured artwork instead of replacing a custom/material texture with a white procedural strip; `SetTexture` and mesh-to-decal switches preserve that artwork.
- The demo's controller-managed cone, line, and target now use their real textured decal backends instead of relying on a separate textureless line strip.
- The `IndicatorController` type dropdown remains available in Play Mode and now replaces and initializes built-in indicators immediately for live testing.
- Cone artwork no longer smears into broad bands or kinked edges across ramp and stair side faces.

## [2.3.0] - 2026-08-19

### Added
- Optional URP `DecalProjector` render backend for cone, line, and target indicators through `IndicatorOptions.UseDecal` / `IndicatorSettings.UseDecal`.
- Terrain-conforming projection across uneven floors, ramps, stairs, and opaque vertical surfaces.
- Tight projector footprints, configurable projection depth/draw distance/fade start, and an emission-only decal shader aimed at mobile Screen Space decals.
- A compact per-cone hit-length lookup texture, avoiding large fragment-uniform arrays on mobile GPUs.
- **Tools → Walldoff Studios → Aim Indicators V2 → Configure URP Decals** setup command and matching inspector controls.
- Runtime switching between mesh and decal backends and validation for unsupported 2D/parabolic/curved combinations.
- EditMode, PlayMode, shader-pass, material-ownership, and backend-switching tests.

### Changed
- The package now targets Unity 6 and URP 17 directly.
- The PC and Mobile demo renderer assets include the Decal Renderer Feature configured for Screen Space (deferred renderers use URP's GBuffer equivalent).

## [2.2.0] - 2026-08-19

### Added
- `CurvedIndicator` for left/right planar boomerang paths that start at the player's position.
- Full elliptical rings (`ArcDegrees = 360`) and shorter bends through the same curved path API.
- Curved path controls for arc angle, direction, range, ovalness, thickness, point count, and texture tiling.
- Code-first `IndicatorFactory.CreateCurved(...)` creation and packaged curved-indicator materials.
- EditMode and PlayMode coverage for curved indicator creation and runtime use.

## [2.1.0] - 2026-08-19

### Added
- Code-first `IndicatorFactory.CreateIndicator(...)` API and typed `CreateCone`, `CreateLine`, `CreateParabolic`, and `CreateTarget` helpers.
- `Transform.CreateIndicator(...)` convenience extensions; any transform can be an indicator parent.
- Partial `IndicatorOptions` overrides. Unspecified values retain `IndicatorSettings` defaults.
- `IIndicator`, capability interfaces, injectable `IIndicatorFactory`/`IIndicatorMaterialProvider`, and optional `IIndicatorCollection` abstractions.
- Generic creation for custom `IndicatorBase` implementations with `IndicatorType.CUSTOM`.
- Packaged runtime default materials, including shader references needed in player builds.
- Automatic endpoint creation for code-created parabolic indicators.
- EditMode coverage for factory creation, defaults, arbitrary parenting, optional grouping, and custom indicator types.

### Changed
- `IndicatorController` is now an optional collection rather than a required parent. It can register indicators located anywhere.
- Indicator initialization is explicit and idempotent, so factory results are usable immediately.
- `IndicatorSettings` properties are writable from code and can apply partial options.
- Runtime geometry-affecting option updates rebuild the required buffers/meshes safely.
- Controller batch operations target capability interfaces instead of concrete indicator types.
- Removing all indicators from the controller inspector no longer deletes unrelated children.
- Cone obstacle lengths use frame-rate-independent smoothing while retaining the configurable hit lerp speed.

## [2.0.0] - 2026-08-19

### Added
- Initial release of Aim Indicators as a UPM package.
- Job System based mesh generation for cone and parabolic indicators.
- Batched `RaycastCommand` hit detection for cone and line indicators in 3D.
- Runtime FOV changes on the cone indicator: `ConeIndicator.SetFOV` / `IndicatorController.SetConeFOV` lerp the cone angle without rebuilding the mesh (directions are computed in the vertex shader).
- Distance-adaptive parabolic arcs: height scales with aim distance, fixed vertex pairs redistribute evenly along the path, texture tiling follows path length.

### Changed
- All code moved to the `WalldoffStudios.AimIndicatorsV2` namespace.
- Only the built-in input system is supported; the new Input System dependency was removed.

### Removed
- `resolution` setting on the parabolic indicator (replaced by a fixed point count that stretches with the path).
