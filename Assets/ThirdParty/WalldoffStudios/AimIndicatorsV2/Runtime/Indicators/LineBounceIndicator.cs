using System.Collections;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>
    /// A fixed-total-range line that reflects from 2D or 3D colliders. Collision
    /// bundles are solved sequentially because every segment depends on the normal
    /// found by the previous segment. Sharp features use spatially resolved normals
    /// so adjacent collider faces cannot alternate under tiny aim changes.
    /// </summary>
    public sealed partial class LineBounceIndicator : IndicatorBase
    {
        private const int MaximumSupportedBounces = 16;
        private const int MaximumPointCount = MaximumSupportedBounces + 2;
        private const int MaximumSegmentCount = MaximumSupportedBounces + 1;
        private const float MinimumSegmentLength = 0.001f;
        private const float SelfHitNudge = 0.005f;

        private sealed class ApplyOptionsState
        {
            public bool UpdateRoutineRunning;
            public bool IsDrawing;
            public bool RaycastBuffersCreated;
            public int SolvedPointCount;
            public int SolvedBounceCount;
            public int LastRaycastCount;
            public float SolvedLength;
            public Vector3[] SolvedWorldPoints;
            public Vector3[] SolvedLocalPoints;
            public Vector3[] PreviousWorldPoints;
            public Vector3[] TargetWorldPoints;
            public DecalProjector[] SegmentProjectors;
            public PolylineRibbonMesh Ribbon;
        }

        private static readonly int IndicatorShape = Shader.PropertyToID("_IndicatorType");
        private static readonly int UseMeshVertices = Shader.PropertyToID("_UseMeshVertices");

        private readonly Vector3[] solvedWorldPoints = new Vector3[MaximumPointCount];
        private readonly Vector3[] solvedLocalPoints = new Vector3[MaximumPointCount];
        private readonly Vector3[] previousWorldPoints = new Vector3[MaximumPointCount];
        private readonly Vector3[] targetWorldPoints = new Vector3[MaximumPointCount];
        private readonly RaycastHit2D[] raycastHits2D = new RaycastHit2D[8];
        private readonly DecalProjector[] segmentProjectors =
            new DecalProjector[MaximumSegmentCount];

        private NativeArray<RaycastCommand> raycastCommands;
        private NativeArray<RaycastHit> raycastResults;
        private PolylineRibbonMesh ribbon;
        private Coroutine updateRoutine;
        private bool isDrawing;
        private int solvedPointCount;
        private int solvedBounceCount;
        private int lastRaycastCount;
        private float solvedLength;

        public int SolvedPointCount => solvedPointCount;
        public int SolvedBounceCount => solvedBounceCount;
        public int LastRaycastCount => lastRaycastCount;
        public float SolvedLength => solvedLength;

        public override Vector3 EndPointWorld
        {
            get
            {
                return solvedPointCount > 0
                    ? solvedWorldPoints[solvedPointCount - 1]
                    : base.EndPointWorld;
            }
        }

        public override Quaternion EndPointRotationWorld
        {
            get
            {
                if (solvedPointCount < 2) return transform.rotation;
                Vector3 direction = solvedWorldPoints[solvedPointCount - 1] -
                                    solvedWorldPoints[solvedPointCount - 2];
                if (direction.sqrMagnitude < MinimumSegmentLength * MinimumSegmentLength)
                    return transform.rotation;
                direction.Normalize();
                return Is2D
                    ? Quaternion.LookRotation(transform.forward, direction)
                    : Quaternion.LookRotation(direction, transform.up);
            }
        }

        protected override void SetIndicatorType() =>
            IndicatorType = IndicatorType.LINE_BOUNCE;

        protected override void OnInitialize()
        {
            ToggleAimRenderer(false);
            isDrawing = ShouldDisplayIndicator(AimVisibilityRequested) &&
                        settings.UseHitDetection;
            SolveAndRenderPath();
            SetSegmentProjectorVisibility(AimVisibilityRequested);
            StartUpdateRoutineIfNeeded();
        }

        private void OnEnable()
        {
            if (IsInitialized == false) return;

            if (Application.isPlaying && settings.UseHitDetection)
                ResizeRaycastBuffers();
            SolveAndRenderPath();
            StartUpdateRoutineIfNeeded();
        }

        private void OnDisable()
        {
            StopUpdateRoutine();
            DisposeRaycastBuffers();
        }

        protected override void OnDestroy()
        {
            StopUpdateRoutine();
            DisposeRaycastBuffers();
            base.OnDestroy();
        }

        protected override object CaptureDerivedApplyOptionsState()
        {
            return new ApplyOptionsState
            {
                UpdateRoutineRunning = updateRoutine != null,
                IsDrawing = isDrawing,
                RaycastBuffersCreated = raycastCommands.IsCreated ||
                                        raycastResults.IsCreated,
                SolvedPointCount = solvedPointCount,
                SolvedBounceCount = solvedBounceCount,
                LastRaycastCount = lastRaycastCount,
                SolvedLength = solvedLength,
                SolvedWorldPoints = (Vector3[])solvedWorldPoints.Clone(),
                SolvedLocalPoints = (Vector3[])solvedLocalPoints.Clone(),
                PreviousWorldPoints = (Vector3[])previousWorldPoints.Clone(),
                TargetWorldPoints = (Vector3[])targetWorldPoints.Clone(),
                SegmentProjectors = (DecalProjector[])segmentProjectors.Clone(),
                Ribbon = ribbon,
            };
        }

        protected override void RestoreDerivedApplyOptionsState(object state)
        {
            if (!(state is ApplyOptionsState snapshot)) return;

            StopUpdateRoutine();
            DisposeRaycastBuffers();

            isDrawing = snapshot.IsDrawing;
            solvedPointCount = snapshot.SolvedPointCount;
            solvedBounceCount = snapshot.SolvedBounceCount;
            lastRaycastCount = snapshot.LastRaycastCount;
            solvedLength = snapshot.SolvedLength;
            System.Array.Copy(snapshot.SolvedWorldPoints, solvedWorldPoints,
                solvedWorldPoints.Length);
            System.Array.Copy(snapshot.SolvedLocalPoints, solvedLocalPoints,
                solvedLocalPoints.Length);
            System.Array.Copy(snapshot.PreviousWorldPoints, previousWorldPoints,
                previousWorldPoints.Length);
            System.Array.Copy(snapshot.TargetWorldPoints, targetWorldPoints,
                targetWorldPoints.Length);
            System.Array.Copy(snapshot.SegmentProjectors, segmentProjectors,
                segmentProjectors.Length);
            ribbon = snapshot.Ribbon;

            if (snapshot.RaycastBuffersCreated && Application.isPlaying)
                ResizeRaycastBuffers();

            // Bounce ribbons are updated in place, so restore the accepted centerline
            // when a rejected option changed the existing generated mesh.
            if (ribbon != null && ribbon.Mesh != null &&
                meshFilter.sharedMesh == ribbon.Mesh && solvedPointCount >= 2)
            {
                UpdateRibbon();
            }

            if (snapshot.UpdateRoutineRunning) StartUpdateRoutineIfNeeded();
        }

        public override void OnValuesUpdated()
        {
            base.OnValuesUpdated();
            SetRenderFloat(IndicatorShape, 1.0f);
            if (UsesDecal == false) SetRenderFloat(UseMeshVertices, 1.0f);

            isDrawing = ShouldDisplayIndicator(AimVisibilityRequested) &&
                        settings.UseHitDetection;
            if (Application.isPlaying && settings.UseHitDetection)
            {
                ResizeRaycastBuffers();
            }
            else
            {
                DisposeRaycastBuffers();
            }

            SolveAndRenderPath();
            SetSegmentProjectorVisibility(AimVisibilityRequested);
            StartUpdateRoutineIfNeeded();
        }

        public override void ToggleAim(bool toggle)
        {
            ToggleAimRenderer(toggle);
            isDrawing = ShouldDisplayIndicator(AimVisibilityRequested) &&
                        settings.UseHitDetection;
            SetSegmentProjectorVisibility(AimVisibilityRequested);

            if (Application.isPlaying && isDrawing) ResizeRaycastBuffers();
            StartUpdateRoutineIfNeeded();
        }

        /// <summary>Immediately resolves collisions and updates the active backend.</summary>
        public void RefreshPath()
        {
            SolveAndRenderPath();
        }

        /// <summary>Returns a solved centerline point in world space.</summary>
        public Vector3 GetSolvedPointWorld(int index)
        {
            if (index < 0 || index >= solvedPointCount)
                throw new System.ArgumentOutOfRangeException(nameof(index));
            return solvedWorldPoints[index];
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
                    SolveAndRenderSmoothedPath();
                    timer = 0.0f;
                }

                yield return null;
            }

            updateRoutine = null;
        }

        private void SolveAndRenderPath()
        {
            bool disposeTemporaryBuffers = Application.isPlaying == false;
            try
            {
                SolvePath();
                RenderSolvedPath();
            }
            finally
            {
                if (disposeTemporaryBuffers) DisposeRaycastBuffers();
            }
        }

        private void SolveAndRenderSmoothedPath()
        {
            int previousPointCount = solvedPointCount;
            int previousBounceCount = solvedBounceCount;
            float previousLength = solvedLength;

            // The rendered path is stored locally so it follows this transform between
            // collision solves, just like the straight line. Compare the next solve
            // against that currently visible path rather than stale world positions.
            for (int i = 0; i < previousPointCount; i++)
                previousWorldPoints[i] = transform.TransformPoint(solvedLocalPoints[i]);

            SolvePath();
            int targetPointCount = solvedPointCount;
            int targetBounceCount = solvedBounceCount;
            float targetLength = solvedLength;
            int latestRaycastCount = lastRaycastCount;
            for (int i = 0; i < targetPointCount; i++)
                targetWorldPoints[i] = solvedWorldPoints[i];

            if (HasMeaningfulPathChange(previousPointCount, targetPointCount) == false)
            {
                // If a topology transition has converged inside the configured dead
                // zone, collapse its extra visual point before stopping updates.
                if (previousPointCount != targetPointCount ||
                    previousBounceCount != targetBounceCount)
                {
                    RenderSolvedPath();
                    return;
                }

                RestorePreviousPath(
                    previousPointCount,
                    previousBounceCount,
                    previousLength);
                lastRaycastCount = latestRaycastCount;
                return;
            }

            SmoothPathTowardTarget(
                previousPointCount,
                targetPointCount,
                targetBounceCount,
                targetLength);
            RenderSolvedPath();
        }

        private bool HasMeaningfulPathChange(
            int previousPointCount,
            int targetPointCount)
        {
            float minimumDistanceSquared =
                settings.MinDistanceForUpdate * settings.MinDistanceForUpdate;
            int comparisonPointCount = Mathf.Max(
                previousPointCount,
                targetPointCount);
            for (int i = 0; i < comparisonPointCount; i++)
            {
                Vector3 previousPoint = previousWorldPoints[
                    Mathf.Min(i, previousPointCount - 1)];
                Vector3 targetPoint = targetWorldPoints[
                    Mathf.Min(i, targetPointCount - 1)];
                if ((targetPoint - previousPoint).sqrMagnitude >
                    minimumDistanceSquared)
                {
                    return true;
                }
            }

            return false;
        }

        private void SmoothPathTowardTarget(
            int previousPointCount,
            int targetPointCount,
            int targetBounceCount,
            float targetLength)
        {
            int outputPointCount = Mathf.Max(previousPointCount, targetPointCount);
            for (int i = 0; i < outputPointCount; i++)
            {
                Vector3 previousPoint = previousWorldPoints[
                    Mathf.Min(i, previousPointCount - 1)];
                Vector3 targetPoint = targetWorldPoints[
                    Mathf.Min(i, targetPointCount - 1)];
                solvedWorldPoints[i] = i == 0
                    ? targetPoint
                    : Vector3.Lerp(previousPoint, targetPoint, settings.LerpTime);
            }

            solvedPointCount = outputPointCount;
            solvedBounceCount = targetBounceCount;
            RecalculateSolvedLength();

            // Lerp(…, 1) is an immediate update. Also remove temporary points once
            // a disappearing bounce has smoothly collapsed onto the target endpoint.
            if (settings.LerpTime >= 1.0f ||
                HasConvergedOnTarget(targetPointCount))
            {
                solvedPointCount = targetPointCount;
                solvedLength = targetLength;
                for (int i = 0; i < targetPointCount; i++)
                    solvedWorldPoints[i] = targetWorldPoints[i];
            }
        }

        private bool HasConvergedOnTarget(int targetPointCount)
        {
            if (solvedPointCount <= targetPointCount) return false;

            float minimumDistanceSquared =
                MinimumSegmentLength * MinimumSegmentLength;
            for (int i = targetPointCount - 1; i < solvedPointCount; i++)
            {
                if ((solvedWorldPoints[i] -
                     targetWorldPoints[targetPointCount - 1]).sqrMagnitude >
                    minimumDistanceSquared)
                {
                    return false;
                }
            }

            return true;
        }

        private void RestorePreviousPath(
            int previousPointCount,
            int previousBounceCount,
            float previousLength)
        {
            solvedPointCount = previousPointCount;
            solvedBounceCount = previousBounceCount;
            solvedLength = previousLength;
            for (int i = 0; i < previousPointCount; i++)
                solvedWorldPoints[i] = previousWorldPoints[i];
        }

        private void RecalculateSolvedLength()
        {
            solvedLength = 0.0f;
            for (int i = 1; i < solvedPointCount; i++)
            {
                solvedLength += Vector3.Distance(
                    solvedWorldPoints[i - 1],
                    solvedWorldPoints[i]);
            }
        }

        private void RenderSolvedPath()
        {
            for (int i = 0; i < solvedPointCount; i++)
                solvedLocalPoints[i] = transform.InverseTransformPoint(solvedWorldPoints[i]);

            if (UsesDecal)
            {
                ReleaseMeshBackend();
                UpdateSegmentProjectors();
            }
            else
            {
                DisableAdditionalProjectors();
                UpdateMesh();
            }
        }

        private void SolvePath()
        {
            solvedPointCount = 1;
            solvedBounceCount = 0;
            solvedLength = 0.0f;
            lastRaycastCount = 0;
            solvedWorldPoints[0] = transform.position;
            if (UsesSurfaceFollowing && TryProjectToSurface(
                    solvedWorldPoints[0],
                    out Vector3 projectedOrigin,
                    out _))
            {
                solvedWorldPoints[0] = projectedOrigin;
            }

            Vector3 direction = Is2D ? transform.up : transform.forward;
            if (direction.sqrMagnitude <= MinimumSegmentLength * MinimumSegmentLength)
                direction = Is2D ? Vector3.up : Vector3.forward;
            direction.Normalize();

            float remainingRange = settings.Range;
            Vector3 segmentStart = solvedWorldPoints[0];

            if (settings.UseHitDetection == false)
            {
                AppendSolvedPoint(segmentStart + direction * remainingRange);
                solvedLength = remainingRange;
                return;
            }

            ResizeRaycastBuffers();
            float castNudge = 0.0f;
            int maxBounces = Mathf.Min(settings.MaxBounces, MaximumSupportedBounces);

            while (remainingRange > MinimumSegmentLength &&
                   solvedPointCount < MaximumPointCount)
            {
                if (TryGetNearestHit(
                        segmentStart,
                        direction,
                        remainingRange,
                        castNudge,
                        out float hitDistance,
                        out Vector3 hitNormal))
                {
                    hitDistance = Mathf.Clamp(hitDistance, MinimumSegmentLength, remainingRange);
                    Vector3 physicalHitPoint = segmentStart + direction * hitDistance;
                    if (UsesSurfaceFollowing && TryProjectToSurface(
                            physicalHitPoint,
                            out Vector3 projectedHitPoint,
                            out _))
                    {
                        physicalHitPoint = projectedHitPoint;
                    }
                    bool canReflect = solvedBounceCount < maxBounces;

                    if (canReflect)
                    {
                        AppendSolvedPoint(physicalHitPoint);
                        solvedLength += hitDistance;
                        remainingRange -= hitDistance;

                        Vector3 reflected = Vector3.Reflect(direction, hitNormal);
                        if (UsesSurfaceFollowing)
                            reflected = Vector3.ProjectOnPlane(reflected, transform.up);
                        if (reflected.sqrMagnitude <= MinimumSegmentLength * MinimumSegmentLength ||
                            remainingRange <= MinimumSegmentLength)
                        {
                            break;
                        }

                        direction = reflected.normalized;
                        segmentStart = physicalHitPoint;
                        solvedBounceCount++;
                        castNudge = Mathf.Min(SelfHitNudge, remainingRange * 0.25f);
                        continue;
                    }

                    // After the configured reflection budget is exhausted, the
                    // indicator ends at the next physical impact.
                    AppendSolvedPoint(physicalHitPoint);
                    solvedLength += hitDistance;
                    break;
                }

                Vector3 endPoint = segmentStart + direction * remainingRange;
                if (UsesSurfaceFollowing && TryProjectToSurface(
                        endPoint,
                        out Vector3 projectedEndPoint,
                        out _))
                {
                    endPoint = projectedEndPoint;
                }
                AppendSolvedPoint(endPoint);
                solvedLength += remainingRange;
                break;
            }

            if (solvedPointCount == 1)
            {
                AppendSolvedPoint(solvedWorldPoints[0] + direction * MinimumSegmentLength);
                solvedLength = MinimumSegmentLength;
            }
        }

    }
}
