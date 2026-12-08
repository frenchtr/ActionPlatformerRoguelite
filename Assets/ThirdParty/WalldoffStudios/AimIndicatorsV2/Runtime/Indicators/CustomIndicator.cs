using System;
using System.Collections;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// A user-authored cubic spline path driven by three normalized AnimationCurves.
    /// The forward curve controls progress over <see cref="IndicatorSettings.Range"/>,
    /// while the lateral and height curves are multiplied by their own local-space
    /// scales. Unity evaluates AnimationCurve keys with cubic Hermite interpolation,
    /// so key tangents directly control the shape of the indicator.
    /// </summary>
    public class CustomIndicator : IndicatorBase
    {
        private const float MinimumSegmentLength = 0.00001f;
        private const int MaximumDecalSegmentCount = 128;

        private sealed class ApplyOptionsState
        {
            public bool UpdateRoutineRunning;
            public bool IsDrawing;
            public bool HitDetected;
            public bool HasExactEndPoint;
            public bool RaycastBuffersCreated;
            public int AllocatedHitResolution;
            public int RibbonPointCapacity;
            public int ActiveDecalSegmentCount;
            public int LastRaycastCount;
            public float RenderedFraction;
            public float RenderedPathLength;
            public Vector3 ExactEndPointLocal;
            public Vector3[] CollisionSamplesWorld;
            public Vector3[] VisualLocalPoints;
            public PolylineRibbonMesh Ribbon;
            public DecalProjector[] SegmentProjectors;
            public Vector3[] DecalWorldPoints;
            public float[] DecalCumulativeLengths;
        }

        private static readonly int IndicatorShape = Shader.PropertyToID("_IndicatorType");
        private static readonly int UseMeshVertices = Shader.PropertyToID("_UseMeshVertices");
        private static readonly int PathScale = Shader.PropertyToID("_PathScale");

        private readonly RaycastHit2D[] raycastHits2D = new RaycastHit2D[8];
        private readonly DecalProjector[] segmentProjectors =
            new DecalProjector[MaximumDecalSegmentCount];
        private readonly Vector3[] decalWorldPoints =
            new Vector3[MaximumDecalSegmentCount + 1];
        private readonly float[] decalCumulativeLengths =
            new float[MaximumDecalSegmentCount + 1];

        private NativeArray<RaycastCommand> raycastCommands;
        private NativeArray<RaycastHit> raycastResults;
        private Vector3[] collisionSamplesWorld = Array.Empty<Vector3>();
        private Vector3[] visualLocalPoints = Array.Empty<Vector3>();
        private PolylineRibbonMesh ribbon;
        private Coroutine updateRoutine;
        private bool isDrawing;
        private bool hitDetected;
        private bool hasExactEndPoint;
        private int allocatedHitResolution;
        private int ribbonPointCapacity;
        private int activeDecalSegmentCount;
        private int lastRaycastCount;
        private float renderedFraction = 1.0f;
        private float renderedPathLength;
        private Vector3 exactEndPointLocal;

        /// <summary>True when the most recent solve stopped at an obstacle.</summary>
        public bool HitDetected => hitDetected;

        /// <summary>
        /// Number of centerline casts issued by the most recent solve. When hit
        /// detection is enabled this equals <see cref="IndicatorSettings.SplineHitResolution"/>.
        /// </summary>
        public int LastRaycastCount => lastRaycastCount;

        /// <summary>Normalized spline parameter currently visible after collision truncation.</summary>
        public float RenderedFraction => renderedFraction;

        /// <summary>Length of the currently rendered sampled centerline in local space.</summary>
        public float RenderedPathLength => renderedPathLength;

        /// <summary>Number of centerline points used by the visual ribbon.</summary>
        public int RenderedPointCount => visualLocalPoints.Length;

        public Vector3 RenderedEndPointWorld
        {
            get
            {
                return transform.TransformPoint(
                    hasExactEndPoint
                        ? exactEndPointLocal
                        : EvaluatePathLocal(renderedFraction));
            }
        }

        public override Vector3 EndPointWorld
        {
            get
            {
                return RenderedEndPointWorld;
            }
        }

        public override Quaternion EndPointRotationWorld
        {
            get
            {
                float previousFraction = Mathf.Max(0.0f, renderedFraction - 0.001f);
                Vector3 previous = transform.TransformPoint(
                    EvaluatePathLocal(previousFraction));
                Vector3 direction = RenderedEndPointWorld - previous;
                if (direction.sqrMagnitude < 0.000001f) return transform.rotation;
                direction.Normalize();
                return Is2D
                    ? Quaternion.LookRotation(transform.forward, direction)
                    : Quaternion.LookRotation(direction, transform.up);
            }
        }

        /// <summary>The normalized forward-distance spline.</summary>
        public AnimationCurve ForwardCurve
        {
            get => Settings.SplineForwardCurve;
            set => SetPathCurves(value, null, null);
        }

        /// <summary>The normalized side-to-side spline.</summary>
        public AnimationCurve LateralCurve
        {
            get => Settings.SplineLateralCurve;
            set => SetPathCurves(null, value, null);
        }

        /// <summary>The normalized vertical spline used by 3D paths.</summary>
        public AnimationCurve HeightCurve
        {
            get => Settings.SplineHeightCurve;
            set => SetPathCurves(null, null, value);
        }

        // CUSTOM remains available to third-party IndicatorBase subclasses. This
        // built-in implementation opts into the package's line-style defaults.
        protected override IndicatorType? DefaultMaterialType => IndicatorType.LINE;

        protected override void SetIndicatorType() =>
            IndicatorType = IndicatorType.CUSTOM;

        protected override void OnInitialize()
        {
            ApplyShapeProperties();
            ToggleAimRenderer(false);
            isDrawing = ShouldDisplayIndicator(AimVisibilityRequested) &&
                        settings.UseHitDetection;
            RefreshPathInternal();
            SetSegmentProjectorVisibility(AimVisibilityRequested);
            StartUpdateRoutineIfNeeded();
        }

        private void OnEnable()
        {
            if (IsInitialized == false) return;

            if (settings.UseHitDetection) EnsureCollisionBuffers();
            RefreshPathInternal();
            StartUpdateRoutineIfNeeded();
        }

        private void OnDisable()
        {
            StopUpdateRoutine();
            DisposeCollisionBuffers();
        }

        protected override void OnDestroy()
        {
            StopUpdateRoutine();
            DisposeCollisionBuffers();
            base.OnDestroy();
        }

        protected override object CaptureDerivedApplyOptionsState()
        {
            return new ApplyOptionsState
            {
                UpdateRoutineRunning = updateRoutine != null,
                IsDrawing = isDrawing,
                HitDetected = hitDetected,
                HasExactEndPoint = hasExactEndPoint,
                RaycastBuffersCreated = raycastCommands.IsCreated ||
                                        raycastResults.IsCreated,
                AllocatedHitResolution = allocatedHitResolution,
                RibbonPointCapacity = ribbonPointCapacity,
                ActiveDecalSegmentCount = activeDecalSegmentCount,
                LastRaycastCount = lastRaycastCount,
                RenderedFraction = renderedFraction,
                RenderedPathLength = renderedPathLength,
                ExactEndPointLocal = exactEndPointLocal,
                CollisionSamplesWorld = (Vector3[])collisionSamplesWorld.Clone(),
                VisualLocalPoints = (Vector3[])visualLocalPoints.Clone(),
                Ribbon = ribbon,
                SegmentProjectors = (DecalProjector[])segmentProjectors.Clone(),
                DecalWorldPoints = (Vector3[])decalWorldPoints.Clone(),
                DecalCumulativeLengths =
                    (float[])decalCumulativeLengths.Clone(),
            };
        }

        protected override void RestoreDerivedApplyOptionsState(object state)
        {
            if (!(state is ApplyOptionsState snapshot)) return;

            StopUpdateRoutine();
            DisposeCollisionBuffers();

            isDrawing = snapshot.IsDrawing;
            hitDetected = snapshot.HitDetected;
            hasExactEndPoint = snapshot.HasExactEndPoint;
            allocatedHitResolution = snapshot.AllocatedHitResolution;
            ribbonPointCapacity = snapshot.RibbonPointCapacity;
            activeDecalSegmentCount = snapshot.ActiveDecalSegmentCount;
            lastRaycastCount = snapshot.LastRaycastCount;
            renderedFraction = snapshot.RenderedFraction;
            renderedPathLength = snapshot.RenderedPathLength;
            exactEndPointLocal = snapshot.ExactEndPointLocal;
            collisionSamplesWorld = snapshot.CollisionSamplesWorld;
            visualLocalPoints = snapshot.VisualLocalPoints;
            ribbon = snapshot.Ribbon;
            Array.Copy(snapshot.SegmentProjectors, segmentProjectors,
                segmentProjectors.Length);
            Array.Copy(snapshot.DecalWorldPoints, decalWorldPoints,
                decalWorldPoints.Length);
            Array.Copy(snapshot.DecalCumulativeLengths, decalCumulativeLengths,
                decalCumulativeLengths.Length);

            if (snapshot.RaycastBuffersCreated && Application.isPlaying)
            {
                EnsureCollisionBuffers();
                collisionSamplesWorld = snapshot.CollisionSamplesWorld;
                allocatedHitResolution = snapshot.AllocatedHitResolution;
            }

            // PolylineRibbonMesh updates in place. Reapply the accepted points in
            // case the rejected options mutated the same generated Mesh instance.
            if (ribbon != null && ribbon.Mesh != null &&
                meshFilter.sharedMesh == ribbon.Mesh &&
                visualLocalPoints.Length >= 2)
            {
                ribbon.Update(
                    visualLocalPoints,
                    visualLocalPoints.Length,
                    settings.MeshWidth,
                    Is2D ? Vector3.forward : Vector3.up);
            }

            if (snapshot.UpdateRoutineRunning) StartUpdateRoutineIfNeeded();
        }

        public override void OnValuesUpdated()
        {
            base.OnValuesUpdated();
            ApplyShapeProperties();

            isDrawing = ShouldDisplayIndicator(AimVisibilityRequested) &&
                        settings.UseHitDetection;
            if (settings.UseHitDetection)
                EnsureCollisionBuffers();
            else
                DisposeCollisionBuffers();

            RefreshPathInternal();
            SetSegmentProjectorVisibility(AimVisibilityRequested);
            StartUpdateRoutineIfNeeded();
        }

        public override void ToggleAim(bool toggle)
        {
            ToggleAimRenderer(toggle);
            isDrawing = ShouldDisplayIndicator(AimVisibilityRequested) &&
                        settings.UseHitDetection;
            SetSegmentProjectorVisibility(AimVisibilityRequested);

            // Edit Mode has no update loop to consume persistent buffers. Explicit
            // refreshes allocate TempJob storage and release it before returning.
            if (isDrawing && Application.isPlaying) EnsureCollisionBuffers();
            StartUpdateRoutineIfNeeded();
        }

        /// <summary>Immediately resolves collisions and rebuilds the sampled path.</summary>
        public void RefreshPath()
        {
            RefreshPathInternal();
        }

        /// <summary>
        /// Replaces any non-null curve and refreshes the path. Passing null preserves
        /// that axis, matching the partial-override behavior of IndicatorOptions.
        /// </summary>
        public void SetPathCurves(
            AnimationCurve forward,
            AnimationCurve lateral,
            AnimationCurve height)
        {
            IndicatorSettings currentSettings = Settings;
            if (forward != null) currentSettings.SplineForwardCurve = forward;
            if (lateral != null) currentSettings.SplineLateralCurve = lateral;
            if (height != null) currentSettings.SplineHeightCurve = height;
            if (IsInitialized) RefreshPathInternal();
        }

        /// <summary>
        /// Evaluates the complete, untruncated path in indicator-local space.
        /// Curve time is normalized to 0..1. In 2D the path occupies local XY and
        /// the height curve is ignored; in 3D it occupies local XYZ.
        /// </summary>
        public Vector3 EvaluatePathLocal(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            IndicatorSettings currentSettings = Settings;
            float forward = currentSettings.SplineForwardCurve.Evaluate(fraction) *
                            currentSettings.Range;
            float lateral = currentSettings.SplineLateralCurve.Evaluate(fraction) *
                            currentSettings.SplineLateralScale;

            if (Is2D)
                return new Vector3(lateral, forward, 0.0f);

            float height = currentSettings.SplineHeightCurve.Evaluate(fraction) *
                           currentSettings.SplineHeightScale;
            return new Vector3(lateral, height, forward);
        }

        public Vector3 EvaluatePathWorld(float fraction)
        {
            return transform.TransformPoint(EvaluatePathLocal(fraction));
        }

        /// <summary>Returns a currently rendered visual sample in world space.</summary>
        public Vector3 GetRenderedPointWorld(int index)
        {
            if (index < 0 || index >= visualLocalPoints.Length)
                throw new ArgumentOutOfRangeException(nameof(index));

            return transform.TransformPoint(visualLocalPoints[index]);
        }

        private void StartUpdateRoutineIfNeeded()
        {
            if (Application.isPlaying == false || isActiveAndEnabled == false ||
                isDrawing == false)
            {
                StopUpdateRoutine();
                return;
            }

            if (updateRoutine == null)
                updateRoutine = StartCoroutine(UpdatePathRoutine());
        }

        private void StopUpdateRoutine()
        {
            if (updateRoutine != null) StopCoroutine(updateRoutine);
            updateRoutine = null;
        }

        private IEnumerator UpdatePathRoutine()
        {
            float timer = settings.TimeBetweenRaycasts;
            while (isDrawing)
            {
                timer += Time.deltaTime;
                if (timer >= settings.TimeBetweenRaycasts)
                {
                    RefreshPathInternal();
                    timer = 0.0f;
                }

                yield return null;
            }

            updateRoutine = null;
        }

        private void RefreshPathInternal()
        {
            bool disposeTemporaryBuffers = Application.isPlaying == false;
            try
            {
                renderedFraction = SolveCollisionFraction();
                RebuildVisualPath(renderedFraction);
            }
            finally
            {
                if (disposeTemporaryBuffers) DisposeNativeCollisionBuffers();
            }
        }

        private void RebuildVisualPath(float endFraction)
        {
            endFraction = Mathf.Clamp01(endFraction);
            int pointCount = settings.SplinePoints;
            if (visualLocalPoints.Length != pointCount)
                visualLocalPoints = new Vector3[pointCount];

            renderedPathLength = 0.0f;
            for (int pointIndex = 0; pointIndex < pointCount; pointIndex++)
            {
                float visualFraction = (float)pointIndex / (pointCount - 1);
                float splineFraction = visualFraction * endFraction;
                Vector3 point = EvaluatePathLocal(splineFraction);
                if (pointIndex == pointCount - 1 && hasExactEndPoint)
                    point = exactEndPointLocal;

                visualLocalPoints[pointIndex] = point;
                if (pointIndex > 0)
                {
                    renderedPathLength += Vector3.Distance(
                        visualLocalPoints[pointIndex - 1],
                        point);
                }
            }

            ApplyShapeProperties();
            SetRenderFloat(
                PathScale,
                Mathf.Max(1.0f, renderedPathLength * settings.TextureTiling));

            if (UsesDecal)
            {
                ReleaseMeshBackend();
                UpdateSegmentProjectors(endFraction);
            }
            else
            {
                DisableAdditionalProjectors();
                UpdateMeshBackend(pointCount);
            }
        }

        private void UpdateMeshBackend(int pointCount)
        {
            if (ribbon == null || ribbonPointCapacity != pointCount)
            {
                ribbon = new PolylineRibbonMesh(pointCount, "Custom Spline Indicator");
                ribbonPointCapacity = pointCount;
            }

            ribbon.Update(
                visualLocalPoints,
                pointCount,
                settings.MeshWidth,
                Is2D ? Vector3.forward : Vector3.up);

            if (meshFilter.sharedMesh != ribbon.Mesh)
            {
                meshFilter.sharedMesh = ribbon.Mesh;
                TrackGeneratedMesh();
            }
        }

        private void ReleaseMeshBackend()
        {
            meshFilter.sharedMesh = null;
            TrackGeneratedMesh();
            ribbon = null;
            ribbonPointCapacity = 0;
        }

        private void ApplyShapeProperties()
        {
            SetRenderFloat(IndicatorShape, 1.0f);
            if (UsesDecal == false) SetRenderFloat(UseMeshVertices, 1.0f);
        }

        private float SolveCollisionFraction()
        {
            lastRaycastCount = 0;
            hitDetected = false;
            hasExactEndPoint = false;
            if (settings.UseHitDetection == false) return 1.0f;

            EnsureCollisionBuffers();
            int resolution = settings.SplineHitResolution;
            Vector3 previousRawSample = transform.position;
            for (int sampleIndex = 0; sampleIndex <= resolution; sampleIndex++)
            {
                float fraction = (float)sampleIndex / resolution;
                Vector3 rawSample = EvaluatePathWorld(fraction);
                Vector3 pathSample = rawSample;

                if (UsesSurfaceFollowing && TryProjectToSurface(
                        rawSample,
                        out Vector3 projectedSample,
                        out _))
                {
                    pathSample = projectedSample;
                }
                else if (UsesSurfaceFollowing && sampleIndex > 0)
                {
                    pathSample = collisionSamplesWorld[sampleIndex - 1] +
                                 (rawSample - previousRawSample);
                }

                collisionSamplesWorld[sampleIndex] = pathSample;
                previousRawSample = rawSample;
            }

            bool foundHit = Is2D
                ? SampledPathCollisionUtility.TryFindFirstHit2D(
                    collisionSamplesWorld,
                    resolution,
                    raycastHits2D,
                    settings.ObstacleMask,
                    transform.up,
                    settings.DrawDebug,
                    settings.TimeBetweenRaycasts,
                    out int hitSegment,
                    out float distanceIntoHitSegment)
                : SampledPathCollisionUtility.TryFindFirstHit3D(
                    collisionSamplesWorld,
                    resolution,
                    raycastCommands,
                    raycastResults,
                    settings.ObstacleMask,
                    transform.forward,
                    settings.DrawDebug,
                    settings.TimeBetweenRaycasts,
                    out hitSegment,
                    out distanceIntoHitSegment);

            lastRaycastCount = resolution;
            if (foundHit == false) return 1.0f;

            hitDetected = true;
            float solvedFraction =
                SampledPathCollisionUtility.GetFractionAtPathDistance(
                    collisionSamplesWorld,
                    resolution,
                    hitSegment,
                    distanceIntoHitSegment,
                    Mathf.Max(0.0f, settings.Offset),
                    out Vector3 exactEndPointWorld);
            exactEndPointLocal = transform.InverseTransformPoint(exactEndPointWorld);
            hasExactEndPoint = true;
            return solvedFraction;
        }

        private void EnsureCollisionBuffers()
        {
            int resolution = settings.SplineHitResolution;
            SampledPathCollisionUtility.EnsureNativeBuffers(
                ref raycastCommands,
                ref raycastResults,
                resolution,
                Is2D == false,
                Application.isPlaying ? Allocator.Persistent : Allocator.TempJob);

            if (collisionSamplesWorld.Length != resolution + 1)
            {
                collisionSamplesWorld = new Vector3[resolution + 1];
            }
            allocatedHitResolution = resolution;
        }

        private void DisposeNativeCollisionBuffers()
        {
            SampledPathCollisionUtility.DisposeNativeBuffers(
                ref raycastCommands,
                ref raycastResults);
        }

        private void DisposeCollisionBuffers()
        {
            DisposeNativeCollisionBuffers();
            allocatedHitResolution = 0;
        }

        private void UpdateSegmentProjectors(float endFraction)
        {
            int requestedSegments = Mathf.Min(
                settings.SplineDecalResolution,
                MaximumDecalSegmentCount);
            int segmentCount = Mathf.Clamp(
                Mathf.CeilToInt(requestedSegments * endFraction),
                1,
                requestedSegments);
            activeDecalSegmentCount = segmentCount;
            segmentProjectors[0] = DecalProjector;

            decalCumulativeLengths[0] = 0.0f;
            for (int pointIndex = 0; pointIndex <= segmentCount; pointIndex++)
            {
                float fraction = endFraction * pointIndex / segmentCount;
                Vector3 localPoint = EvaluatePathLocal(fraction);
                if (pointIndex == segmentCount && hasExactEndPoint)
                    localPoint = exactEndPointLocal;

                // A spline decal represents the top-down footprint, just like the
                // parabolic decal backend. Height remains meaningful for mesh paths.
                localPoint.y = 0.0f;
                decalWorldPoints[pointIndex] = transform.TransformPoint(localPoint);
                if (pointIndex > 0)
                {
                    decalCumulativeLengths[pointIndex] =
                        decalCumulativeLengths[pointIndex - 1] +
                        Vector3.Distance(
                            decalWorldPoints[pointIndex - 1],
                            decalWorldPoints[pointIndex]);
                }
            }

            float totalLength = Mathf.Max(
                decalCumulativeLengths[segmentCount],
                MinimumSegmentLength);
            SetRenderFloat(
                PathScale,
                Mathf.Max(1.0f, totalLength * settings.TextureTiling));

            Vector3 preferredNormal = transform.up.sqrMagnitude > MinimumSegmentLength
                ? transform.up.normalized
                : Vector3.up;
            for (int segmentIndex = 0; segmentIndex < segmentCount; segmentIndex++)
            {
                DecalProjector projector = GetOrCreateSegmentProjector(segmentIndex);
                Vector3 start = decalWorldPoints[segmentIndex];
                Vector3 segment = decalWorldPoints[segmentIndex + 1] - start;
                float segmentLength = Mathf.Max(segment.magnitude, MinimumSegmentLength);
                Vector3 direction = segment.sqrMagnitude >
                                    MinimumSegmentLength * MinimumSegmentLength
                    ? segment.normalized
                    : transform.forward;

                Vector3 lateral = Vector3.Cross(preferredNormal, direction);
                if (lateral.sqrMagnitude <=
                    MinimumSegmentLength * MinimumSegmentLength)
                {
                    lateral = transform.right;
                }
                lateral.Normalize();
                Vector3 projectionNormal =
                    Vector3.Cross(direction, lateral).normalized;

                Transform projectorTransform = projector.transform;
                projectorTransform.position = start;
                projectorTransform.rotation =
                    Quaternion.LookRotation(-projectionNormal, direction);
                projectorTransform.localScale = Vector3.one;

                projector.material = OwnedDecalMaterial;
                ApplyDecalProjectorSettings(projector);
                ConfigureDecalProjector(
                    projector,
                    settings.MeshWidth,
                    segmentLength,
                    new Vector2(0.0f, segmentLength * 0.5f));
                projector.uvScale = new Vector2(
                    1.0f,
                    segmentLength / totalLength);
                projector.uvBias = new Vector2(
                    0.0f,
                    decalCumulativeLengths[segmentIndex] / totalLength);
            }

            SegmentDecalProjectorUtility.DeactivateFrom(
                segmentProjectors,
                segmentCount);

            SetSegmentProjectorVisibility(AimVisibilityRequested);
        }

        private DecalProjector GetOrCreateSegmentProjector(int segmentIndex)
        {
            DecalProjector projector = segmentProjectors[segmentIndex];
            if (ReferenceEquals(projector, null) == false)
                return projector;

            projector = segmentIndex == 0
                ? DecalProjector
                : CreateAdditionalDecalProjector(
                    $"Aim Indicator Spline Segment {segmentIndex + 1}");
            segmentProjectors[segmentIndex] = projector;
            return projector;
        }

        private void SetSegmentProjectorVisibility(bool visible)
        {
            if (UsesDecal == false) return;
            SegmentDecalProjectorUtility.SetVisibility(
                segmentProjectors,
                activeDecalSegmentCount,
                ShouldDisplayIndicator(visible));
        }

        private void DisableAdditionalProjectors()
        {
            SegmentDecalProjectorUtility.DeactivateFrom(segmentProjectors, 1);
            activeDecalSegmentCount = 0;
        }
    }
}
