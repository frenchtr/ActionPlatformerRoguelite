using System.Collections;
using Unity.Collections;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// Displays a planar elliptical arc that starts at the indicator origin, which
    /// is the bottom of the ellipse, and sweeps left or right. CurvedPoints controls
    /// visual smoothness while CurvedHitResolution independently controls collision
    /// accuracy and cost. Automatic collision changes use the shared world-space
    /// update dead zone and interpolation factor; explicit refreshes remain immediate.
    /// </summary>
    public class CurvedIndicator : IndicatorBase
    {
        private const float MinimumSegmentLength = 0.00001f;
        private const int ShaderVertexCapacity = 800;

        private sealed class ApplyOptionsState
        {
            public bool UpdateRoutineRunning;
            public bool IsDrawing;
            public bool HitDetected;
            public bool RenderedHitDetected;
            public bool NativeCollisionBuffersCreated;
            public int AllocatedHitResolution;
            public int MeshPointCount;
            public int LastRaycastCount;
            public float RenderedFraction;
            public float RenderedPathLength;
            public Vector3 ExactEndPointLocal;
            public bool HasExactEndPoint;
            public bool ReserveShaderVertexCapacity;
            public Vector3[] CollisionSamplesWorld;
            public Vector3[] VisualCenters;
            public Vector4[] VertPoints;
            public Vector4[] ShaderVertPoints;
        }

        private static readonly int VertPoints = Shader.PropertyToID("_VertPoints");
        private static readonly int PathScale = Shader.PropertyToID("_PathScale");
        private static readonly int IndicatorShape = Shader.PropertyToID("_IndicatorType");
        private static readonly int CurveArcDegrees = Shader.PropertyToID("_CurveArcDegrees");
        private static readonly int CurveDirection = Shader.PropertyToID("_CurveDirection");
        private static readonly int CurveOvalness = Shader.PropertyToID("_CurveOvalness");
        private static readonly int CurveThicknessRatio =
            Shader.PropertyToID("_CurveThicknessRatio");
        private static readonly int CurveRenderedFraction =
            Shader.PropertyToID("_CurveRenderedFraction");

        private readonly RaycastHit2D[] raycastHits2D = new RaycastHit2D[8];

        private NativeArray<RaycastCommand> raycastCommands;
        private NativeArray<RaycastHit> raycastResults;
        private Vector3[] collisionSamplesWorld = System.Array.Empty<Vector3>();
        private Vector3[] visualCenters = System.Array.Empty<Vector3>();
        private Vector4[] vertPoints = System.Array.Empty<Vector4>();
        private readonly Vector4[] shaderVertPoints =
            new Vector4[ShaderVertexCapacity];
        private Coroutine updateRoutine;
        private bool isDrawing;
        private bool hitDetected;
        private bool renderedHitDetected;
        private int allocatedHitResolution;
        private int meshPointCount;
        private int lastRaycastCount;
        private float renderedFraction = 1.0f;
        private float renderedPathLength;
        private Vector3 exactEndPointLocal;
        private bool hasExactEndPoint;
        private bool reserveShaderVertexCapacity;

        public bool HitDetected => hitDetected;
        public int LastRaycastCount => lastRaycastCount;
        public float RenderedFraction => renderedFraction;
        public float RenderedPathLength => renderedPathLength;
        public Vector3 RenderedEndPointWorld
        {
            get
            {
                return transform.TransformPoint(
                    hasExactEndPoint
                        ? exactEndPointLocal
                        : EvaluateCenterLocal(renderedFraction));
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
                    EvaluateCenterLocal(previousFraction));
                Vector3 direction = RenderedEndPointWorld - previous;
                if (direction.sqrMagnitude < 0.000001f) return transform.rotation;
                direction.Normalize();
                return Is2D
                    ? Quaternion.LookRotation(transform.forward, direction)
                    : Quaternion.LookRotation(direction, transform.up);
            }
        }

        protected override void SetIndicatorType() => IndicatorType = IndicatorType.CURVED;

        protected override void OnInitialize()
        {
            SetRenderFloat(IndicatorShape, 3.0f);
            ToggleAimRenderer(false);
            isDrawing = ShouldDisplayIndicator(AimVisibilityRequested) &&
                        settings.UseHitDetection;
            EnsureGeometry();
            RefreshPathInternal();
            StartUpdateRoutineIfNeeded();
        }

        private void OnEnable()
        {
            if (IsInitialized == false) return;

            EnsureGeometry();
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
                RenderedHitDetected = renderedHitDetected,
                NativeCollisionBuffersCreated = raycastCommands.IsCreated ||
                                                raycastResults.IsCreated,
                AllocatedHitResolution = allocatedHitResolution,
                MeshPointCount = meshPointCount,
                LastRaycastCount = lastRaycastCount,
                RenderedFraction = renderedFraction,
                RenderedPathLength = renderedPathLength,
                ExactEndPointLocal = exactEndPointLocal,
                HasExactEndPoint = hasExactEndPoint,
                ReserveShaderVertexCapacity = reserveShaderVertexCapacity,
                CollisionSamplesWorld = (Vector3[])collisionSamplesWorld.Clone(),
                VisualCenters = (Vector3[])visualCenters.Clone(),
                VertPoints = (Vector4[])vertPoints.Clone(),
                ShaderVertPoints = (Vector4[])shaderVertPoints.Clone(),
            };
        }

        protected override void RestoreDerivedApplyOptionsState(object state)
        {
            if (!(state is ApplyOptionsState snapshot)) return;

            StopUpdateRoutine();
            DisposeNativeCollisionBuffers();

            isDrawing = snapshot.IsDrawing;
            hitDetected = snapshot.HitDetected;
            renderedHitDetected = snapshot.RenderedHitDetected;
            allocatedHitResolution = snapshot.AllocatedHitResolution;
            meshPointCount = snapshot.MeshPointCount;
            lastRaycastCount = snapshot.LastRaycastCount;
            renderedFraction = snapshot.RenderedFraction;
            renderedPathLength = snapshot.RenderedPathLength;
            exactEndPointLocal = snapshot.ExactEndPointLocal;
            hasExactEndPoint = snapshot.HasExactEndPoint;
            reserveShaderVertexCapacity = snapshot.ReserveShaderVertexCapacity;
            collisionSamplesWorld = snapshot.CollisionSamplesWorld;
            visualCenters = snapshot.VisualCenters;
            vertPoints = snapshot.VertPoints;
            System.Array.Copy(
                snapshot.ShaderVertPoints,
                shaderVertPoints,
                Mathf.Min(snapshot.ShaderVertPoints.Length,
                    shaderVertPoints.Length));

            // Edit Mode collision solves own TempJob buffers only for the duration
            // of the solve, so a stable snapshot never retains native allocations.
            if (snapshot.NativeCollisionBuffersCreated && Application.isPlaying)
                EnsureCollisionBuffers();
            if (snapshot.UpdateRoutineRunning) StartUpdateRoutineIfNeeded();
        }

        public override void OnValuesUpdated()
        {
            base.OnValuesUpdated();
            SetRenderFloat(IndicatorShape, 3.0f);
            EnsureGeometry();

            isDrawing = ShouldDisplayIndicator(AimVisibilityRequested) &&
                        settings.UseHitDetection;
            if (settings.UseHitDetection)
            {
                EnsureCollisionBuffers();
            }
            else
            {
                DisposeCollisionBuffers();
            }

            RefreshPathInternal();
            StartUpdateRoutineIfNeeded();
        }

        public override void ToggleAim(bool toggle)
        {
            ToggleAimRenderer(toggle);
            isDrawing = ShouldDisplayIndicator(AimVisibilityRequested) &&
                        settings.UseHitDetection;

            // In Edit Mode no update coroutine follows this call. Native buffers
            // are therefore allocated only by an explicit solve, whose finally block
            // disposes them before returning.
            if (isDrawing && Application.isPlaying) EnsureCollisionBuffers();
            StartUpdateRoutineIfNeeded();
        }

        /// <summary>Immediately performs one collision solve and redraws the curve.</summary>
        public void RefreshPath()
        {
            RefreshPathInternal();
        }

        private void StartUpdateRoutineIfNeeded()
        {
            if (Application.isPlaying == false || isActiveAndEnabled == false ||
                isDrawing == false)
            {
                StopUpdateRoutine();
                return;
            }

            if (updateRoutine == null) updateRoutine = StartCoroutine(UpdatePathRoutine());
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
                    RefreshSmoothedPathInternal();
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
                renderedHitDetected = hitDetected;
                RecomputePath(renderedFraction);
            }
            finally
            {
                if (disposeTemporaryBuffers) DisposeNativeCollisionBuffers();
            }
        }

        private void RefreshSmoothedPathInternal()
        {
            float previousFraction = renderedFraction;
            bool previousHasExactEndPoint = hasExactEndPoint;
            Vector3 previousExactEndPointLocal = exactEndPointLocal;
            bool previousRenderedHitDetected = renderedHitDetected;

            float targetFraction = SolveCollisionFraction();
            bool targetHitDetected = hitDetected;
            bool targetHasExactEndPoint = hasExactEndPoint;
            Vector3 targetExactEndPointLocal = exactEndPointLocal;

            if (HasMeaningfulPathChange(
                    targetFraction,
                    targetHasExactEndPoint,
                    targetExactEndPointLocal) == false)
            {
                // A hit appearing or disappearing changes the path topology. Once
                // that transition enters the dead zone, finish it instead of leaving
                // a nearly full (or nearly truncated) curve indefinitely.
                if (previousRenderedHitDetected != targetHitDetected)
                {
                    ApplyTargetPath(
                        targetFraction,
                        targetHitDetected,
                        targetHasExactEndPoint,
                        targetExactEndPointLocal);
                    return;
                }

                renderedFraction = previousFraction;
                hasExactEndPoint = previousHasExactEndPoint;
                exactEndPointLocal = previousExactEndPointLocal;
                return;
            }

            if (settings.LerpTime >= 1.0f)
            {
                ApplyTargetPath(
                    targetFraction,
                    targetHitDetected,
                    targetHasExactEndPoint,
                    targetExactEndPointLocal);
                return;
            }

            Vector3 previousEndPointWorld = transform.TransformPoint(
                visualCenters[visualCenters.Length - 1]);
            Vector3 previousCurveEndWorld = transform.TransformPoint(
                EvaluateCenterLocal(previousFraction));
            Vector3 previousEndCorrection =
                previousEndPointWorld - previousCurveEndWorld;

            Vector3 targetCurveEndWorld = transform.TransformPoint(
                EvaluateCenterLocal(targetFraction));
            Vector3 targetEndPointWorld = targetHasExactEndPoint
                ? transform.TransformPoint(targetExactEndPointLocal)
                : targetCurveEndWorld;
            Vector3 targetEndCorrection =
                targetEndPointWorld - targetCurveEndWorld;

            renderedFraction = Mathf.Lerp(
                previousFraction,
                targetFraction,
                settings.LerpTime);
            Vector3 smoothedCurveEndWorld = transform.TransformPoint(
                EvaluateCenterLocal(renderedFraction));
            Vector3 smoothedEndPointWorld = smoothedCurveEndWorld + Vector3.Lerp(
                previousEndCorrection,
                targetEndCorrection,
                settings.LerpTime);
            exactEndPointLocal = transform.InverseTransformPoint(
                smoothedEndPointWorld);
            hasExactEndPoint = true;
            renderedHitDetected = previousRenderedHitDetected;
            RecomputePath(renderedFraction);

            if (previousRenderedHitDetected != targetHitDetected &&
                HasConvergedOnTarget(
                    targetFraction,
                    targetHasExactEndPoint,
                    targetExactEndPointLocal))
            {
                ApplyTargetPath(
                    targetFraction,
                    targetHitDetected,
                    targetHasExactEndPoint,
                    targetExactEndPointLocal);
            }
        }

        private bool HasMeaningfulPathChange(
            float targetFraction,
            bool targetHasExactEndPoint,
            Vector3 targetExactEndPointLocal)
        {
            float minimumDistanceSquared =
                settings.MinDistanceForUpdate * settings.MinDistanceForUpdate;
            return HasPathPointOutsideDistance(
                targetFraction,
                targetHasExactEndPoint,
                targetExactEndPointLocal,
                minimumDistanceSquared);
        }

        private bool HasConvergedOnTarget(
            float targetFraction,
            bool targetHasExactEndPoint,
            Vector3 targetExactEndPointLocal)
        {
            return HasPathPointOutsideDistance(
                targetFraction,
                targetHasExactEndPoint,
                targetExactEndPointLocal,
                MinimumSegmentLength * MinimumSegmentLength) == false;
        }

        private bool HasPathPointOutsideDistance(
            float targetFraction,
            bool targetHasExactEndPoint,
            Vector3 targetExactEndPointLocal,
            float maximumDistanceSquared)
        {
            int pointCount = visualCenters.Length;
            for (int pointIndex = 0; pointIndex < pointCount; pointIndex++)
            {
                float visualFraction = (float)pointIndex / (pointCount - 1);
                Vector3 targetPointLocal = EvaluateCenterLocal(
                    visualFraction * targetFraction);
                if (pointIndex == pointCount - 1 && targetHasExactEndPoint)
                    targetPointLocal = targetExactEndPointLocal;

                Vector3 currentPointWorld = transform.TransformPoint(
                    visualCenters[pointIndex]);
                Vector3 targetPointWorld = transform.TransformPoint(targetPointLocal);
                if ((targetPointWorld - currentPointWorld).sqrMagnitude >
                    maximumDistanceSquared)
                {
                    return true;
                }
            }

            return false;
        }

        private void ApplyTargetPath(
            float targetFraction,
            bool targetHitDetected,
            bool targetHasExactEndPoint,
            Vector3 targetExactEndPointLocal)
        {
            renderedFraction = targetFraction;
            hitDetected = targetHitDetected;
            renderedHitDetected = targetHitDetected;
            hasExactEndPoint = targetHasExactEndPoint;
            exactEndPointLocal = targetExactEndPointLocal;
            RecomputePath(renderedFraction);
        }

        private void EnsureGeometry()
        {
            int requiredPointCount = settings.CurvedPoints;
            if (UsesDecal)
            {
                meshFilter.sharedMesh = null;
                TrackGeneratedMesh();
                meshPointCount = 0;
                vertPoints = System.Array.Empty<Vector4>();
                reserveShaderVertexCapacity = false;
            }
            else
            {
                bool needsMesh = meshPointCount != requiredPointCount;
                if (needsMesh)
                {
                    MeshGenerator.CreateCurvedMesh(
                        requiredPointCount,
                        settings.Thickness,
                        settings.Range,
                        settings.Ovalness,
                        Is2D,
                        meshFilter);
                    TrackGeneratedMesh();
                    meshPointCount = requiredPointCount;
                    reserveShaderVertexCapacity = true;
                }

                int vertexCount = requiredPointCount * 2;
                if (vertPoints.Length != vertexCount)
                    vertPoints = new Vector4[vertexCount];
            }

            if (visualCenters.Length != requiredPointCount)
                visualCenters = new Vector3[requiredPointCount];
        }

        private float SolveCollisionFraction()
        {
            lastRaycastCount = 0;
            hitDetected = false;
            hasExactEndPoint = false;
            if (settings.UseHitDetection == false) return 1.0f;

            EnsureCollisionBuffers();
            int resolution = settings.CurvedHitResolution;
            Vector3 previousRawSample = transform.position;
            for (int sampleIndex = 0; sampleIndex <= resolution; sampleIndex++)
            {
                float fraction = (float)sampleIndex / resolution;
                Vector3 rawSample =
                    transform.TransformPoint(EvaluateCenterLocal(fraction));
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

        private void RecomputePath(float endFraction)
        {
            EnsureGeometry();
            endFraction = Mathf.Clamp01(endFraction);

            float halfThickness = settings.Thickness * 0.5f;
            renderedPathLength = 0.0f;
            Bounds bounds = default;
            int pointCount = settings.CurvedPoints;

            for (int pairIndex = 0; pairIndex < pointCount; pairIndex++)
            {
                float visualFraction = (float)pairIndex / (pointCount - 1);
                float curveFraction = visualFraction * endFraction;
                Vector3 center = EvaluateCenterLocal(curveFraction);
                if (pairIndex == pointCount - 1 && hasExactEndPoint)
                    center = exactEndPointLocal;
                visualCenters[pairIndex] = center;

                if (pairIndex > 0)
                {
                    renderedPathLength += Vector3.Distance(
                        visualCenters[pairIndex - 1],
                        center);
                }
            }

            if (UsesDecal)
            {
                ConfigureCurvedProjector(endFraction);
                return;
            }

            for (int pairIndex = 0; pairIndex < pointCount; pairIndex++)
            {
                Vector3 tangent;
                if (pairIndex == 0)
                    tangent = visualCenters[1] - visualCenters[0];
                else if (pairIndex == pointCount - 1)
                    tangent = visualCenters[pairIndex] - visualCenters[pairIndex - 1];
                else
                    tangent = visualCenters[pairIndex + 1] - visualCenters[pairIndex - 1];

                if (tangent.sqrMagnitude <= MinimumSegmentLength * MinimumSegmentLength)
                {
                    float curveFraction = endFraction * pairIndex / (pointCount - 1);
                    tangent = EvaluateTangentLocal(curveFraction);
                }
                tangent.Normalize();

                Vector3 normal = Is2D
                    ? new Vector3(-tangent.y, tangent.x, 0.0f)
                    : new Vector3(-tangent.z, 0.0f, tangent.x);
                if (normal.sqrMagnitude <= MinimumSegmentLength * MinimumSegmentLength)
                    normal = Vector3.right;
                normal.Normalize();

                int left = pairIndex * 2;
                Vector3 leftPoint = visualCenters[pairIndex] - normal * halfThickness;
                Vector3 rightPoint = visualCenters[pairIndex] + normal * halfThickness;
                vertPoints[left] = leftPoint;
                vertPoints[left + 1] = rightPoint;

                if (pairIndex == 0)
                {
                    bounds = new Bounds(leftPoint, Vector3.zero);
                    bounds.Encapsulate(rightPoint);
                }
                else
                {
                    bounds.Encapsulate(leftPoint);
                    bounds.Encapsulate(rightPoint);
                }
            }

            Vector3 boundsSize = bounds.size;
            boundsSize.x = Mathf.Max(boundsSize.x, 0.01f);
            boundsSize.y = Mathf.Max(boundsSize.y, 0.01f);
            boundsSize.z = Mathf.Max(boundsSize.z, 0.01f);
            bounds.size = boundsSize;
            meshFilter.sharedMesh.bounds = bounds;

            // MaterialPropertyBlock arrays retain their first assigned length.
            // Reserve the shader's full capacity after each geometry rebuild so a
            // later CurvedPoints increase cannot truncate or clear other properties.
            SetRenderVectorArrayWithCapacity(
                VertPoints,
                vertPoints,
                shaderVertPoints,
                ref reserveShaderVertexCapacity);
            SetRenderFloat(
                PathScale,
                Mathf.Max(1.0f, renderedPathLength * settings.TextureTiling));
        }

        private void ConfigureCurvedProjector(float endFraction)
        {
            float lateralRadius = Mathf.Max(settings.Range, 0.01f);
            float depthRadius = Mathf.Max(
                lateralRadius * settings.Ovalness,
                0.01f);
            float thickness = Mathf.Max(settings.Thickness, 0.01f);

            ConfigureDecalProjector(
                lateralRadius * 2.0f + thickness,
                depthRadius * 2.0f + thickness,
                new Vector2(0.0f, depthRadius));

            SetRenderFloat(IndicatorShape, 3.0f);
            SetRenderFloat(CurveArcDegrees, settings.ArcDegrees);
            SetRenderFloat(
                CurveDirection,
                settings.CurveDirection == CurvedIndicatorDirection.LEFT
                    ? -1.0f
                    : 1.0f);
            SetRenderFloat(CurveOvalness, settings.Ovalness);
            SetRenderFloat(CurveThicknessRatio, thickness / lateralRadius);
            SetRenderFloat(CurveRenderedFraction, Mathf.Clamp01(endFraction));
            SetRenderFloat(
                PathScale,
                Mathf.Max(1.0f, renderedPathLength * settings.TextureTiling));
        }

        private Vector3 EvaluateCenterLocal(float fraction)
        {
            float lateralRadius = settings.Range;
            float depthRadius = settings.Range * settings.Ovalness;
            float direction = settings.CurveDirection == CurvedIndicatorDirection.LEFT
                ? -1.0f
                : 1.0f;
            float theta = settings.ArcDegrees * Mathf.Deg2Rad * fraction;
            float lateral = direction * lateralRadius * Mathf.Sin(theta);
            float depth = depthRadius * (1.0f - Mathf.Cos(theta));

            return Is2D
                ? new Vector3(lateral, depth, 0.0f)
                : new Vector3(lateral, 0.0f, depth);
        }

        private Vector3 EvaluateTangentLocal(float fraction)
        {
            float lateralRadius = settings.Range;
            float depthRadius = settings.Range * settings.Ovalness;
            float direction = settings.CurveDirection == CurvedIndicatorDirection.LEFT
                ? -1.0f
                : 1.0f;
            float theta = settings.ArcDegrees * Mathf.Deg2Rad * fraction;
            float tangentLateral = direction * lateralRadius * Mathf.Cos(theta);
            float tangentDepth = depthRadius * Mathf.Sin(theta);
            Vector3 tangent = Is2D
                ? new Vector3(tangentLateral, tangentDepth, 0.0f)
                : new Vector3(tangentLateral, 0.0f, tangentDepth);
            return tangent.sqrMagnitude > MinimumSegmentLength * MinimumSegmentLength
                ? tangent.normalized
                : (Is2D ? Vector3.right : Vector3.right);
        }

        private void EnsureCollisionBuffers()
        {
            int resolution = settings.CurvedHitResolution;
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
    }
}
