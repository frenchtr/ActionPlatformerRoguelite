using UnityEditor;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2.Editor
{
    public partial class IndicatorSettingsEditor
    {
        private PerformanceHint GetAlwaysDisplayHint()
        {
            if (alwaysDisplayIndicator.boolValue == false)
            {
                return Minimal(
                    "When aiming stops, rendering and recurring collision updates can stop. This reduces the indicator's average duty cycle.");
            }

            IndicatorPerformanceLevel overall =
                GetCurrentPerformanceEstimate().OverallLevel;
            IndicatorPerformanceLevel level = overall;
            return new PerformanceHint(
                level,
                "Keeps this indicator's rendering and collision-update loop active even when the player is not aiming. The impact grows with every expensive setting below.",
                PerformanceTuningDirection.Disable,
                "Turn this off unless the indicator must remain visible outside aiming. This lets rendering and collision updates stop during idle time.");
        }

        private PerformanceHint GetTextureHint()
        {
            var texture = mainTex.objectReferenceValue as Texture2D;
            if (texture == null)
            {
                return Minimal(
                    "No override texture is assigned. The material's existing artwork is used, with no extra texture owned by this setting.");
            }

            int largestDimension = Mathf.Max(texture.width, texture.height);
            IndicatorPerformanceLevel level = largestDimension > 2048
                ? IndicatorPerformanceLevel.Moderate
                : largestDimension > 1024
                    ? IndicatorPerformanceLevel.Low
                    : IndicatorPerformanceLevel.Minimal;
            return new PerformanceHint(
                level,
                $"The shader samples one texture either way. This {texture.width}×{texture.height} asset mainly affects GPU memory and bandwidth; compression and mipmaps matter more than this field itself.",
                PerformanceTuningDirection.Simplify,
                "Use the smallest acceptable texture, enable mipmaps for changing camera distance, and choose suitable platform compression. Lowering this field's dimensions matters mainly for memory/bandwidth.");
        }

        private PerformanceHint GetDecalBackendHint()
        {
            if (useDecal.boolValue == false)
            {
                return Minimal(
                    "Uses one simple mesh renderer. This is generally cheaper than projected decals when terrain conformity is not required.");
            }

            IndicatorPerformanceEstimate estimate =
                GetCurrentPerformanceEstimate();
            IndicatorPerformanceLevel level = MaxLevel(
                IndicatorPerformanceLevel.Low,
                estimate.RenderingLevel);
            string projectorText = estimate.RenderObjectCount > 1
                ? $" This setup can use {estimate.RenderObjectCount:N0} projector components."
                : string.Empty;
            return new PerformanceHint(
                level,
                "Decals project a volume onto receiving geometry and add culling, shader, and overdraw work compared with the mesh backend." +
                projectorText,
                PerformanceTuningDirection.UseMesh,
                "Turn Use Terrain Decal off when the indicator does not need to conform to uneven geometry. This switches to one cheaper mesh renderer.");
        }

        private PerformanceHint GetDecalProjectionHint()
        {
            float depth = decalProjectionDepth.floatValue;
            IndicatorPerformanceLevel level = depth > 30.0f
                ? IndicatorPerformanceLevel.High
                : depth > 10.0f
                    ? IndicatorPerformanceLevel.Moderate
                    : IndicatorPerformanceLevel.Low;
            return new PerformanceHint(
                level,
                "A deeper projector volume can intersect more receiver geometry and shade more fragments. Keep it only deep enough to cover expected terrain height changes.",
                PerformanceTuningDirection.Lower,
                "Lower Projection Depth to the smallest value that still reaches the highest and lowest intended receiver surfaces.");
        }

        private PerformanceHint GetDecalDrawDistanceHint()
        {
            float distance = decalDrawDistance.floatValue;
            IndicatorPerformanceLevel level = distance > 250.0f
                ? IndicatorPerformanceLevel.High
                : distance > 100.0f
                    ? IndicatorPerformanceLevel.Moderate
                    : IndicatorPerformanceLevel.Low;
            return new PerformanceHint(
                level,
                "Long draw distances keep projectors visible to more cameras for longer and can increase the number rendered simultaneously. Lower values improve culling.",
                PerformanceTuningDirection.Lower,
                "Lower Draw Distance until projectors disappear just beyond the farthest useful gameplay/camera distance.");
        }

        private PerformanceHint GetRangeHint()
        {
            if (IsSurfaceFollowingActive() && UsesSubdividedSurfaceSolver())
            {
                int segments = Mathf.Max(
                    1,
                    Mathf.CeilToInt(
                        Mathf.Max(0.01f, range.floatValue) /
                        Mathf.Max(0.05f, surfaceSampleDistance.floatValue)));
                IndicatorPerformanceLevel level = GetCurrentPerformanceEstimate().PhysicsLevel;
                return new PerformanceHint(
                    level,
                    $"Surface following divides every angle/width ray into about {segments:N0} terrain segments at this range. Longer paths therefore multiply synchronous terrain and obstacle queries.",
                    PerformanceTuningDirection.Lower,
                    "Lower Range if gameplay allows. If range must stay fixed, raise Sample Spacing instead to reduce the number of surface-profile segments.");
            }

            float currentRange = range.floatValue;
            IndicatorPerformanceLevel rangeLevel = currentRange > 120.0f
                ? IndicatorPerformanceLevel.Moderate
                : IndicatorPerformanceLevel.Low;
            return new PerformanceHint(
                rangeLevel,
                "Range does not change the configured sample count on a flat path, but longer physics rays can cross more broadphase cells and larger indicators can cover more pixels.",
                PerformanceTuningDirection.Lower,
                "Use the shortest range that gameplay needs. For surface-following line/cone/bounce paths, raising Sample Spacing is often a better quality/cost tradeoff than shortening the indicator.");
        }

        private PerformanceHint GetFootprintHint(string reason)
        {
            IndicatorType type = indicatorSettings.IndicatorType;
            float largestExtent = type == IndicatorType.TARGET
                ? radialSize.floatValue
                : Mathf.Max(range.floatValue, type == IndicatorType.CURVED
                    ? thickness.floatValue : meshWidth.floatValue);
            if (type == IndicatorType.CUSTOM)
            {
                largestExtent = Mathf.Max(largestExtent, splineLateralScale.floatValue);
                if (indicator == null || indicator.Is2D == false)
                    largestExtent = Mathf.Max(largestExtent, splineHeightScale.floatValue);
            }
            IndicatorPerformanceLevel level = largestExtent > 150.0f
                ? IndicatorPerformanceLevel.Moderate
                : largestExtent > 60.0f
                    ? IndicatorPerformanceLevel.Low
                    : IndicatorPerformanceLevel.Minimal;
            return new PerformanceHint(
                level,
                reason,
                PerformanceTuningDirection.Lower,
                "Lower this size/angle/extent until the visual footprint is only as large as gameplay requires. This mainly reduces transparent/decal pixel coverage, not query count.");
        }

        private PerformanceHint GetRaycastCountHint(string reason)
        {
            if (useHitDetection.boolValue == false)
            {
                return Minimal(
                    "Hit detection is disabled, so this count currently issues no recurring physics queries.");
            }

            IndicatorPerformanceEstimate estimate =
                GetCurrentPerformanceEstimate();
            IndicatorPerformanceLevel level = MaxLevel(
                IndicatorPerformanceLevel.Low,
                estimate.PhysicsLevel);
            return new PerformanceHint(
                level,
                reason +
                $" Current setup: {(estimate.QueryCountIsWorstCase ? "up to " : string.Empty)}{estimate.PhysicsQueriesPerSolve:N0} total physics queries per solve.",
                PerformanceTuningDirection.Lower,
                "Lower Raycasts until narrow obstacles and edge coverage are just acceptable. Also raise Time Between Raycasts if slightly slower collision response is acceptable.");
        }

        private PerformanceHint GetCollisionIntervalHint()
        {
            if (useHitDetection.boolValue == false)
            {
                return Minimal(
                    "Hit detection is disabled, so no recurring collision solve uses this interval.");
            }

            float interval = timeBetweenRaycasts.floatValue;
            IndicatorPerformanceEstimate estimate = GetCurrentPerformanceEstimate();
            if (interval <= 0.0001f)
            {
                return new PerformanceHint(
                    estimate.PhysicsLevel,
                    $"Zero runs a collision solve every rendered frame ({estimate.PhysicsQueriesPerSolve:N0} queries per solve). The rating accounts for query count and backend; every-frame updates alone do not imply very high cost.",
                    PerformanceTuningDirection.Raise,
                    "Raise this from 0 to roughly 0.05–0.15 seconds. This is usually the clearest way to lower physics cost without reducing collision accuracy.");
            }

            float rate = estimate.SolvesPerSecondAt60Fps;
            IndicatorPerformanceLevel level = estimate.PhysicsLevel;
            return new PerformanceHint(
                level,
                $"This allows up to about {rate:0.#} collision solves per second at 60 FPS. Increasing the delay reduces physics and path-update cost nearly proportionally, at the expense of response latency.",
                PerformanceTuningDirection.Raise,
                "Raise this value until collision response is only just fast enough. Doubling the interval roughly halves solve frequency (up to frame-rate limits).");
        }

        private PerformanceHint GetHitDetectionHint()
        {
            if (useHitDetection.boolValue == false)
            {
                return Minimal(
                    "Disabled, so the recurring collision coroutine and its physics queries do not run for this indicator type.");
            }

            IndicatorPerformanceEstimate estimate =
                GetCurrentPerformanceEstimate();
            IndicatorPerformanceLevel level = MaxLevel(
                IndicatorPerformanceLevel.Low,
                estimate.PhysicsLevel);
            return new PerformanceHint(
                level,
                $"Enables collision sampling: {(estimate.QueryCountIsWorstCase ? "up to " : string.Empty)}{estimate.PhysicsQueriesPerSolve:N0} physics queries per solve with the current settings. Cost also depends on solve interval and collider complexity.",
                PerformanceTuningDirection.Disable,
                "Turn hit detection off for visual-only indicators. If collisions are required, first raise Time Between Raycasts, then lower Raycasts/Hit Resolution.");
        }

        private PerformanceHint GetPhysicsMaskHint(
            SerializedProperty maskProperty,
            bool isActive)
        {
            if (isActive == false)
            {
                return Minimal(
                    "The related physics feature is inactive, so this layer mask currently causes no query work.");
            }

            int layerCount = CountSetBits(maskProperty.intValue);
            if (layerCount == 0)
            {
                return Low(
                    "The mask is empty. Queries may still be submitted, but broadphase filtering returns no matching colliders; disable the related feature to avoid the query calls entirely.",
                    PerformanceTuningDirection.Disable,
                    "Disable the related hit/ground feature if an empty mask is intentional; that avoids submitting queries which cannot hit anything.");
            }

            IndicatorPerformanceLevel level = layerCount > 16
                ? IndicatorPerformanceLevel.Moderate
                : IndicatorPerformanceLevel.Low;
            return new PerformanceHint(
                level,
                $"The mask includes {layerCount} layer{(layerCount == 1 ? string.Empty : "s")}. Tight masks reduce candidate colliders, but scene density and collider shapes determine the real physics cost.",
                PerformanceTuningDirection.Narrow,
                "Remove every layer that cannot be a valid obstacle, surface, or ground hit. A narrower mask lets physics reject unrelated colliders earlier; keep all required gameplay layers.");
        }

        private PerformanceHint GetSurfaceFollowingHint()
        {
            if (followSurface.boolValue == false || useHitDetection.boolValue == false)
            {
                return Minimal(
                    "Disabled, so flat 3D paths can use their cheaper collision path and batched RaycastCommands where supported.");
            }
            if (indicator != null && indicator.Is2D)
            {
                return Minimal(
                    "Ignored in 2D mode, so it currently adds no terrain-projection queries.");
            }
            if (surfaceMask.intValue == 0)
            {
                return Minimal(
                    "Surface Mask is empty, so the runtime falls back to the flat path. Assigning terrain layers activates the additional work.");
            }

            IndicatorPerformanceEstimate estimate =
                GetCurrentPerformanceEstimate();
            return new PerformanceHint(
                estimate.PhysicsLevel,
                UsesSubdividedSurfaceSolver()
                    ? "For every angle/width ray, the path is split by Sample Spacing and performs repeated terrain projections plus obstacle casts on the main thread. This can multiply physics work dramatically."
                    : "Adds one terrain projection query for every collision-resolution sample before the obstacle-query batch. Cost scales directly with Hit/Raycast Detail.",
                PerformanceTuningDirection.Disable,
                UsesSubdividedSurfaceSolver()
                    ? "Turn this off when flat-plane collisions are acceptable. Otherwise raise Sample Spacing and Time Between Raycasts before increasing Raycasts."
                    : "Turn this off when terrain conformity is unnecessary. Otherwise lower Hit/Raycast Detail or raise Time Between Raycasts.");
        }

        private PerformanceHint GetSurfaceProbeHint()
        {
            if (IsSurfaceFollowingActive() == false)
            {
                return Minimal(
                    "Surface following is inactive, so this distance currently does not affect any terrain query.");
            }

            return Low(
                "Longer projection rays can overlap more broadphase cells and colliders. Query count is unchanged; collider density determines the actual cost.",
                PerformanceTuningDirection.Lower,
                "Lower Probe Distance until it only spans the maximum expected height difference around the path. Too little can miss terrain.");
        }

        private PerformanceHint GetSurfaceSpacingHint()
        {
            if (IsSurfaceFollowingActive() == false)
            {
                return Minimal(
                    "Surface following is inactive, so this spacing currently does not generate terrain samples.");
            }
            if (UsesSubdividedSurfaceSolver() == false)
            {
                return Minimal(
                    "Curved and custom paths already use their fixed hit-resolution samples for terrain projection, so this spacing value is not consulted by those indicator types.");
            }

            int segments = Mathf.Max(
                1,
                Mathf.CeilToInt(
                    Mathf.Max(0.01f, range.floatValue) /
                    Mathf.Max(0.05f, surfaceSampleDistance.floatValue)));
            IndicatorPerformanceLevel level = GetCurrentPerformanceEstimate().PhysicsLevel;
            return new PerformanceHint(
                level,
                $"This produces about {segments:N0} terrain segments for each angle/width ray. Halving spacing roughly doubles terrain probes and obstacle casts; use the largest spacing that still follows your terrain.",
                PerformanceTuningDirection.Raise,
                "Raise Sample Spacing until the path only just follows the sharpest relevant terrain. Doubling it roughly halves surface-profile query count.");
        }

        private PerformanceHint GetDebugHint()
        {
            if (drawDebug.boolValue == false)
            {
                return Minimal(
                    "Disabled, so no Scene-view debug lines are submitted for physics samples.");
            }

            IndicatorPerformanceEstimate estimate =
                GetCurrentPerformanceEstimate();
            if (estimate.PhysicsQueriesPerSolve == 0)
                return Minimal("No physics queries are active, so no query debug lines are drawn.");
            IndicatorPerformanceLevel level = estimate.PhysicsQueriesPerSolve > 128
                ? IndicatorPerformanceLevel.High
                : estimate.PhysicsQueriesPerSolve > 32
                    ? IndicatorPerformanceLevel.Moderate
                    : IndicatorPerformanceLevel.Low;
            return new PerformanceHint(
                level,
                "Debug.DrawRay/DrawLine calls are emitted for many sampled queries. This mainly slows the Editor and development diagnostics; disable it for profiling and production builds.",
                PerformanceTuningDirection.Disable,
                "Turn Draw Debug off during profiling and for production. Enable it only while diagnosing collision sampling.");
        }

        private PerformanceHint GetVisualPointHint(
            SerializedProperty pointProperty,
            string reason,
            bool ignoredByDecal = false)
        {
            if (ignoredByDecal)
            {
                return Minimal(
                    "The parabolic decal backend uses a single analytic projector, so mesh Points are currently not used for rendering. They matter again if the mesh backend is selected.");
            }

            int points = pointProperty.intValue;
            IndicatorPerformanceLevel level = points > 300
                ? IndicatorPerformanceLevel.High
                : points > 128
                    ? IndicatorPerformanceLevel.Moderate
                    : IndicatorPerformanceLevel.Low;
            return new PerformanceHint(
                level,
                reason,
                PerformanceTuningDirection.Lower,
                "Lower visual points until the curve silhouette is only just smooth at the closest expected camera distance. This does not reduce collision accuracy.");
        }

        private PerformanceHint GetCollisionResolutionHint(
            SerializedProperty resolutionProperty,
            string reason)
        {
            if (useHitDetection.boolValue == false)
            {
                return Minimal(
                    "Hit detection is disabled, so this resolution currently creates no collision samples or queries.");
            }

            IndicatorPerformanceLevel level = GetCurrentPerformanceEstimate().PhysicsLevel;
            return new PerformanceHint(
                level,
                reason,
                PerformanceTuningDirection.Lower,
                "Lower this collision resolution until the smallest required collider is still detected along the sharpest bend. Raise Time Between Raycasts to reduce frequency separately.");
        }

        private PerformanceHint GetBounceHint()
        {
            if (useHitDetection.boolValue == false)
            {
                return Minimal(
                    "Hit detection is disabled, so the path remains one straight segment and this bounce budget is unused.");
            }

            IndicatorPerformanceEstimate estimate = GetCurrentPerformanceEstimate();
            IndicatorPerformanceLevel level = useDecal.boolValue
                ? MaxLevel(estimate.PhysicsLevel, estimate.RenderingLevel)
                : estimate.PhysicsLevel;
            string decalReason = useDecal.boolValue
                ? " Each resulting segment can also require its own DecalProjector."
                : string.Empty;
            return new PerformanceHint(
                level,
                $"Each reflection can add another full bundle of {raycasts.intValue:N0} physics queries, solved sequentially because later segments depend on earlier hits." +
                decalReason,
                PerformanceTuningDirection.Lower,
                "Lower Max Bounces to the smallest gameplay-required reflection count. Also lower Raycasts because that bundle is repeated for every solved segment.");
        }

        private PerformanceHint GetGroundExtensionHint()
        {
            if (extendToGround.boolValue == false)
            {
                return Minimal(
                    "Disabled, so the parabolic path performs no ground probe or descending fallback queries.");
            }
            if (indicator != null && indicator.Is2D)
            {
                return Minimal(
                    "Ignored in 2D mode, so this currently adds no 3D physics work.");
            }

            if (groundMask.intValue == 0)
            {
                return Low(
                    "Ground Mask is empty, so no physics raycast can be issued. The path still evaluates its empty-air fallback and loops over Ground Checks during each refresh.",
                    PerformanceTuningDirection.Disable,
                    "Turn Extend To Lower Ground off if no Ground Mask is intentional; otherwise assign only the required ground layers and lower Ground Checks.");
            }

            IndicatorPerformanceEstimate estimate =
                GetCurrentPerformanceEstimate();
            return new PerformanceHint(
                MaxLevel(IndicatorPerformanceLevel.Low, estimate.PhysicsLevel),
                $"Adds one downward probe and, when that misses, up to {groundCheckResolution.intValue:N0} trajectory-segment raycasts whenever the path is refreshed.",
                PerformanceTuningDirection.Disable,
                "Turn this off when lower-ground landing is unnecessary. Otherwise lower Ground Checks and keep Ground Mask tightly filtered.");
        }

        private PerformanceHint GetGroundCheckHint()
        {
            if (IsGroundExtensionActive() == false)
            {
                return Minimal(
                    "Ground extension is inactive for this indicator, so no fallback segment checks use this value.");
            }

            int checks = groundCheckResolution.intValue;
            if (groundMask.intValue == 0)
            {
                return new PerformanceHint(
                    checks > 256
                        ? IndicatorPerformanceLevel.Moderate
                        : IndicatorPerformanceLevel.Low,
                    "The empty mask prevents actual raycasts, but the fallback still loops over this many trajectory segments. Assigning a Ground Mask turns it into a direct worst-case physics-query count.",
                    PerformanceTuningDirection.Lower,
                    "Lower Ground Checks to reduce fallback-loop work, or disable Extend To Lower Ground if the empty mask is intentional.");
            }

            IndicatorPerformanceLevel level = checks > 256
                ? IndicatorPerformanceLevel.VeryHigh
                : checks > 96
                    ? IndicatorPerformanceLevel.High
                    : checks > 24
                        ? IndicatorPerformanceLevel.Moderate
                        : IndicatorPerformanceLevel.Low;
            return new PerformanceHint(
                level,
                "This is a direct worst-case physics-query count after the initial downward probe. Higher values catch smaller landing surfaces but cost proportionally more per path refresh.",
                PerformanceTuningDirection.Lower,
                "Lower Ground Checks until the smallest valid landing surface is still found. Values around 16–32 are a useful starting range.");
        }

        private PerformanceHint GetSplineCurveHint(SerializedProperty curveProperty)
        {
            AnimationCurve curve = curveProperty.animationCurveValue;
            int keyCount = curve != null ? curve.length : 0;
            int evaluations = Mathf.Max(
                splinePoints.intValue,
                useHitDetection.boolValue ? splineHitResolution.intValue : 0);
            if (useDecal.boolValue)
                evaluations += splineDecalResolution.intValue + 1;
            IndicatorPerformanceLevel level = keyCount > 12 && evaluations > 192
                ? IndicatorPerformanceLevel.Moderate
                : IndicatorPerformanceLevel.Low;
            return new PerformanceHint(
                level,
                $"AnimationCurve evaluation runs across visual, collision, and decal samples (roughly {evaluations:N0} evaluations for this axis during a full refresh). Extra keys can add some CPU work, but sample counts are the main control.",
                PerformanceTuningDirection.Simplify,
                "Remove redundant curve keys where the shape remains unchanged. For larger savings, lower Visual Detail, Raycast Detail, or Decal Detail because those control evaluation count.");
        }

        private PerformanceHint GetSplineDecalHint()
        {
            if (useDecal.boolValue == false)
            {
                return Minimal(
                    "The mesh backend is active, so no spline segment projectors use this value.");
            }

            int segments = splineDecalResolution.intValue;
            IndicatorPerformanceLevel level = segments > 48
                ? IndicatorPerformanceLevel.VeryHigh
                : segments > 12
                    ? IndicatorPerformanceLevel.High
                    : segments > 4
                        ? IndicatorPerformanceLevel.Moderate
                        : IndicatorPerformanceLevel.Low;
            return new PerformanceHint(
                level,
                $"A fully visible spline uses {segments:N0} pooled DecalProjector component{(segments == 1 ? string.Empty : "s")}. Every segment adds transform/projector updates, culling, a projected draw, and possible overdraw; this is often the dominant decal setting.",
                PerformanceTuningDirection.Lower,
                "Lower Decal Detail until the projected spline only just appears smooth. Start around 8–16; switch to the mesh backend for the largest saving when conformity is unnecessary.");
        }

        private bool IsSurfaceFollowingActive()
        {
            return useHitDetection.boolValue &&
                   followSurface.boolValue &&
                   surfaceMask.intValue != 0 &&
                   (indicator == null || indicator.Is2D == false);
        }

        private bool IsGroundExtensionActive()
        {
            return extendToGround.boolValue &&
                   (indicator == null || indicator.Is2D == false);
        }

        private bool UsesSubdividedSurfaceSolver()
        {
            if (indicatorSettings == null) return false;
            return indicatorSettings.IndicatorType == IndicatorType.CONE ||
                   indicatorSettings.IndicatorType == IndicatorType.LINE ||
                   indicatorSettings.IndicatorType == IndicatorType.LINE_BOUNCE;
        }

        private static int CountSetBits(int value)
        {
            uint bits = unchecked((uint)value);
            int count = 0;
            while (bits != 0u)
            {
                bits &= bits - 1u;
                count++;
            }
            return count;
        }

        private static PerformanceHint Minimal(
            string reason,
            PerformanceTuningDirection tuningDirection =
                PerformanceTuningDirection.None,
            string recommendation = null)
        {
            return new PerformanceHint(
                IndicatorPerformanceLevel.Minimal,
                reason,
                tuningDirection,
                recommendation);
        }

        private static PerformanceHint Low(
            string reason,
            PerformanceTuningDirection tuningDirection =
                PerformanceTuningDirection.None,
            string recommendation = null)
        {
            return new PerformanceHint(
                IndicatorPerformanceLevel.Low,
                reason,
                tuningDirection,
                recommendation);
        }

        private static PerformanceHint Moderate(
            string reason,
            PerformanceTuningDirection tuningDirection =
                PerformanceTuningDirection.None,
            string recommendation = null)
        {
            return new PerformanceHint(
                IndicatorPerformanceLevel.Moderate,
                reason,
                tuningDirection,
                recommendation);
        }

        private static PerformanceHint High(
            string reason,
            PerformanceTuningDirection tuningDirection =
                PerformanceTuningDirection.None,
            string recommendation = null)
        {
            return new PerformanceHint(
                IndicatorPerformanceLevel.High,
                reason,
                tuningDirection,
                recommendation);
        }

        private static PerformanceHint VeryHigh(
            string reason,
            PerformanceTuningDirection tuningDirection =
                PerformanceTuningDirection.None,
            string recommendation = null)
        {
            return new PerformanceHint(
                IndicatorPerformanceLevel.VeryHigh,
                reason,
                tuningDirection,
                recommendation);
        }
    }
}
