using System.Collections;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    public class LineIndicator : IndicatorBase
    {
        // Shared with target/parabolic/curved property blocks so component-type
        // replacement cannot lock _VertPoints to a smaller first assignment.
        private const int ShaderVertexCapacity = 800;
        private const float MinimumTransformScale = 0.000001f;

        private sealed class ApplyOptionsState
        {
            public float HitDistance;
            public bool ReserveShaderVertexCapacity;
            public bool IsDrawing;
            public bool DrawingRoutineRunning;
            public bool RaycastBuffersCreated;
            public Vector4[] VertPoints;
            public Vector4[] ShaderVertPoints;
        }

        private float hitDistance;
        private bool reserveShaderVertexCapacity;
        private Coroutine drawingRoutine;
        private bool isDrawing;

        private readonly RaycastHit2D[] rayhit2D = new RaycastHit2D[4];
        private NativeArray<RaycastCommand> raycastCommands;
        private NativeArray<RaycastHit> raycastResults;

        private Vector4[] vertPoints = System.Array.Empty<Vector4>();
        private readonly Vector4[] shaderVertPoints =
            new Vector4[ShaderVertexCapacity];
        private static readonly int VertPoints = Shader.PropertyToID("_VertPoints");
        private static readonly int IndicatorShape = Shader.PropertyToID("_IndicatorType");
        private static readonly int UseMeshVertices = Shader.PropertyToID("_UseMeshVertices");

        /// <summary>The current obstacle-truncated distance in indicator-local units.</summary>
        public float HitDistance => hitDistance;

        public override Vector3 EndPointWorld
        {
            get
            {
                float distance = Mathf.Max(0.0f, hitDistance);
                Vector3 localEnd = Is2D
                    ? Vector3.up * distance
                    : Vector3.forward * distance;
                return transform.TransformPoint(localEnd);
            }
        }

        protected override void SetIndicatorType() => IndicatorType = IndicatorType.LINE;

        protected override void OnInitialize()
        {
            hitDistance = settings.Range;
            SetRenderFloat(IndicatorShape, 1.0f);
            if (UsesDecal == false) SetRenderFloat(UseMeshVertices, 0.0f);
            CreateGeometry();
            if (Application.isPlaying && settings.UseHitDetection) ResizeRaycastBuffers();
            ToggleAimRenderer(false);
            isDrawing = ShouldDisplayIndicator(AimVisibilityRequested) &&
                        settings.UseHitDetection;
            StartDrawingRoutineIfNeeded();
        }

        private void OnEnable()
        {
            if (Application.isPlaying && IsInitialized && settings.UseHitDetection)
                ResizeRaycastBuffers();

            if (IsInitialized) StartDrawingRoutineIfNeeded();
        }

        private void OnDisable()
        {
            if (drawingRoutine != null) StopCoroutine(drawingRoutine);
            drawingRoutine = null;
        }

        protected override void OnDestroy()
        {
            DisposeRaycastBuffers();
            base.OnDestroy();
        }

        protected override object CaptureDerivedApplyOptionsState()
        {
            return new ApplyOptionsState
            {
                HitDistance = hitDistance,
                ReserveShaderVertexCapacity = reserveShaderVertexCapacity,
                IsDrawing = isDrawing,
                DrawingRoutineRunning = drawingRoutine != null,
                RaycastBuffersCreated = raycastCommands.IsCreated ||
                                        raycastResults.IsCreated,
                VertPoints = (Vector4[])vertPoints.Clone(),
                ShaderVertPoints = (Vector4[])shaderVertPoints.Clone(),
            };
        }

        protected override void RestoreDerivedApplyOptionsState(object state)
        {
            if (!(state is ApplyOptionsState snapshot)) return;

            if (drawingRoutine != null) StopCoroutine(drawingRoutine);
            drawingRoutine = null;

            hitDistance = snapshot.HitDistance;
            reserveShaderVertexCapacity = snapshot.ReserveShaderVertexCapacity;
            isDrawing = snapshot.IsDrawing;
            vertPoints = snapshot.VertPoints;
            System.Array.Copy(
                snapshot.ShaderVertPoints,
                shaderVertPoints,
                Mathf.Min(snapshot.ShaderVertPoints.Length,
                    shaderVertPoints.Length));

            DisposeRaycastBuffers();
            if (snapshot.RaycastBuffersCreated && Is2D == false &&
                UsesSurfaceFollowing == false)
            {
                ResizeRaycastBuffers();
            }

            if (snapshot.DrawingRoutineRunning) StartDrawingRoutineIfNeeded();
        }

        public override void OnValuesUpdated()
        {
            base.OnValuesUpdated();
            SetRenderFloat(IndicatorShape, 1.0f);
            if (UsesDecal == false) SetRenderFloat(UseMeshVertices, 0.0f);

            if (hitDistance <= 0.0f || settings.UseHitDetection == false)
                hitDistance = settings.Range;
            else
                hitDistance = Mathf.Min(hitDistance, settings.Range);

            CreateGeometry();
            if (settings.UseHitDetection &&
                (Application.isPlaying || raycastCommands.IsCreated))
            {
                ResizeRaycastBuffers();
            }
            else if (settings.UseHitDetection == false)
            {
                isDrawing = false;
                if (drawingRoutine != null) StopCoroutine(drawingRoutine);
                drawingRoutine = null;
                DisposeRaycastBuffers();
            }

            UpdateHitPoints();
            isDrawing = ShouldDisplayIndicator(AimVisibilityRequested) &&
                        settings.UseHitDetection;
            StartDrawingRoutineIfNeeded();
        }

        private void ResizeRaycastBuffers(
            Allocator allocator = Allocator.Persistent)
        {
            if (Is2D || UsesSurfaceFollowing)
            {
                DisposeRaycastBuffers();
                return;
            }
            if (raycastCommands.IsCreated && raycastCommands.Length == settings.Raycasts) return;

            DisposeRaycastBuffers();
            raycastCommands = new NativeArray<RaycastCommand>(settings.Raycasts, allocator);
            raycastResults = new NativeArray<RaycastHit>(settings.Raycasts, allocator);
        }

        private void DisposeRaycastBuffers()
        {
            if (raycastCommands.IsCreated) raycastCommands.Dispose();
            if (raycastResults.IsCreated) raycastResults.Dispose();
        }

        private void CreateGeometry()
        {
            if (UsesDecal)
            {
                meshFilter.sharedMesh = null;
                TrackGeneratedMesh();
                vertPoints = System.Array.Empty<Vector4>();
                reserveShaderVertexCapacity = false;
                ConfigureLineProjector(hitDistance);
                return;
            }

            MeshGenerator.CreateLineMesh(settings.MeshWidth, settings.Range, Is2D, meshFilter);
            TrackGeneratedMesh();
            vertPoints = meshFilter.sharedMesh.vertices.ToVector4Array();
            reserveShaderVertexCapacity = true;
            SetVertPoints();
        }

        public override void ToggleAim(bool toggle)
        {
            ToggleAimRenderer(toggle);

            isDrawing = ShouldDisplayIndicator(AimVisibilityRequested) &&
                        settings.UseHitDetection;
            StartDrawingRoutineIfNeeded();
        }

        /// <summary>Immediately resolves hit detection and redraws the line.</summary>
        public void RefreshHitDetection()
        {
            if (settings.UseHitDetection == false)
            {
                hitDistance = settings.Range;
            }
            else
            {
                bool usesTemporaryBuffers = Application.isPlaying == false &&
                                            Is2D == false &&
                                            UsesSurfaceFollowing == false;
                if (Is2D == false && UsesSurfaceFollowing == false)
                {
                    ResizeRaycastBuffers(
                        usesTemporaryBuffers
                            ? Allocator.TempJob
                            : Allocator.Persistent);
                }

                try
                {
                    hitDistance = GetDisplayedHitDistance();
                }
                finally
                {
                    if (usesTemporaryBuffers) DisposeRaycastBuffers();
                }
            }

            UpdateHitPoints();
        }

        private void StartDrawingRoutineIfNeeded()
        {
            if (Application.isPlaying == false || isActiveAndEnabled == false ||
                isDrawing == false)
            {
                if (drawingRoutine != null) StopCoroutine(drawingRoutine);
                drawingRoutine = null;
                return;
            }

            ResizeRaycastBuffers();
            if (drawingRoutine == null)
                drawingRoutine = StartCoroutine(UpdateMeshRoutine());
        }

        private IEnumerator UpdateMeshRoutine()
        {
            float timer = settings.TimeBetweenRaycasts;
            while (isDrawing)
            {
                timer += Time.deltaTime;
                if (timer >= settings.TimeBetweenRaycasts)
                {
                    float newDistance = GetDisplayedHitDistance();
                    if (Mathf.Abs(hitDistance - newDistance) > settings.MinDistanceForUpdate)
                    {
                        // Never ease through a newly encountered obstacle. The line
                        // retracts immediately and only smooths while extending again.
                        hitDistance = newDistance < hitDistance
                            ? newDistance
                            : Mathf.Lerp(hitDistance, newDistance, settings.LerpTime);
                        UpdateHitPoints();
                    }

                    timer = 0.0f;
                }

                yield return null;
            }

            drawingRoutine = null;
        }

        private void UpdateHitPoints()
        {
            if (UsesDecal)
            {
                ConfigureLineProjector(hitDistance);
                return;
            }

            float dist = hitDistance - settings.MeshWidth;
            if (dist < settings.MeshWidth) dist *= 0.75f;
            if (Is2D)
            {
                vertPoints[2].y = dist;
                vertPoints[3].y = dist;
                vertPoints[4].y = hitDistance;
                vertPoints[5].y = hitDistance;
            }
            else
            {
                vertPoints[2].z = dist;
                vertPoints[3].z = dist;
                vertPoints[4].z = hitDistance;
                vertPoints[5].z = hitDistance;
            }

            SetVertPoints();
        }

        private void ConfigureLineProjector(float distance)
        {
            float length = Mathf.Clamp(distance, 0.01f, settings.Range);
            ConfigureDecalProjector(
                settings.MeshWidth,
                length,
                new Vector2(0.0f, length * 0.5f));
        }

        private float GetDisplayedHitDistance()
        {
            float distance;
            bool hitDetected = Is2D
                ? TryGetRayHitDistance2D(out distance)
                : TryGetRayHitDistance3D(out distance);
            return hitDetected
                ? Mathf.Max(0.01f, distance - settings.Offset)
                : settings.Range;
        }

        // 3D hit detection runs as one multithreaded RaycastCommand batch.
        private bool TryGetRayHitDistance3D(out float distance)
        {
            if (UsesSurfaceFollowing)
                return TryGetSurfaceHitDistance3D(out distance);

            float totalWidth = Mathf.Max(0.01f, settings.MeshWidth - settings.EdgePadding);
            float increment = totalWidth / settings.Raycasts;

            Vector3 forward = GetWorldPathDirection(
                out float worldUnitsPerLocalUnit);
            float maxWorldDistance = settings.Range * worldUnitsPerLocalUnit;
            float startX = totalWidth * -0.5f + increment * 0.5f;

            QueryParameters query = new QueryParameters(settings.ObstacleMask);

            for (int i = 0; i < settings.Raycasts; i++)
            {
                Vector3 origin = transform.TransformPoint(
                    Vector3.right * (startX + increment * i));
                raycastCommands[i] = new RaycastCommand(
                    origin,
                    forward,
                    query,
                    maxWorldDistance);

                if (settings.DrawDebug)
                    Debug.DrawRay(origin, forward * maxWorldDistance, Color.red,
                        settings.TimeBetweenRaycasts);
            }

            JobHandle handle = RaycastCommand.ScheduleBatch(raycastCommands, raycastResults, 8);
            handle.Complete();

            distance = settings.Range;
            bool hitDetected = false;
            for (int i = 0; i < settings.Raycasts; i++)
            {
                if (raycastResults[i].collider == null) continue;

                float localHitDistance =
                    raycastResults[i].distance / worldUnitsPerLocalUnit;
                if (hitDetected && localHitDistance > distance) continue;

                distance = localHitDistance;
                hitDetected = true;
            }

            return hitDetected;
        }

        private bool TryGetSurfaceHitDistance3D(out float distance)
        {
            float totalWidth = Mathf.Max(0.01f, settings.MeshWidth - settings.EdgePadding);
            float increment = totalWidth / settings.Raycasts;

            Vector3 forward = GetWorldPathDirection(
                out float worldUnitsPerLocalUnit);
            float maxWorldDistance = settings.Range * worldUnitsPerLocalUnit;
            float startX = -totalWidth * 0.5f + increment * 0.5f;

            distance = settings.Range;
            bool hitDetected = false;
            for (int rayIndex = 0; rayIndex < settings.Raycasts; rayIndex++)
            {
                Vector3 origin = transform.TransformPoint(
                    Vector3.right * (startX + increment * rayIndex));
                if (TryCastAlongSurface(
                        origin,
                        forward,
                        maxWorldDistance,
                        out float rayDistance,
                        out _,
                        out _))
                {
                    float localRayDistance =
                        rayDistance / worldUnitsPerLocalUnit;
                    if (hitDetected == false || localRayDistance <= distance)
                    {
                        distance = localRayDistance;
                        hitDetected = true;
                    }
                }
            }

            return hitDetected;
        }

        private bool TryGetRayHitDistance2D(out float distance)
        {
            float totalWidth = Mathf.Max(0.01f, settings.MeshWidth - settings.EdgePadding);
            float increment = totalWidth / settings.Raycasts;

            Vector3 worldDirection = GetWorldPathDirection(
                out float worldUnitsPerLocalUnit);
            Vector2 direction = new Vector2(
                worldDirection.x,
                worldDirection.y).normalized;
            float maxWorldDistance = settings.Range * worldUnitsPerLocalUnit;
            float startX = totalWidth * -0.5f + increment * 0.5f;

            distance = settings.Range;
            bool hitDetected = false;

            for (int i = 0; i < settings.Raycasts; i++)
            {
                Vector3 origin = transform.TransformPoint(
                    Vector3.right * (startX + increment * i));

                if (settings.DrawDebug)
                    Debug.DrawRay(origin, direction * maxWorldDistance, Color.red,
                        settings.TimeBetweenRaycasts);

                int hitCount = Physics2D.RaycastNonAlloc(
                    origin,
                    direction,
                    rayhit2D,
                    maxWorldDistance,
                    settings.ObstacleMask);

                for (int j = 0; j < hitCount; j++)
                {
                    if (rayhit2D[j].collider == null) continue;

                    float localHitDistance =
                        rayhit2D[j].distance / worldUnitsPerLocalUnit;
                    if (hitDetected == false || localHitDistance <= distance)
                    {
                        distance = localHitDistance;
                        hitDetected = true;
                    }
                }
            }

            return hitDetected;
        }

        // Mesh vertices and projector sizes are authored in indicator-local units,
        // while Unity physics reports world distances. Transform one local path unit
        // to derive both the world cast length and the inverse hit conversion.
        private Vector3 GetWorldPathDirection(
            out float worldUnitsPerLocalUnit)
        {
            Vector3 localDirection = Is2D ? Vector3.up : Vector3.forward;
            Vector3 worldStep = transform.TransformVector(localDirection);
            worldUnitsPerLocalUnit = Mathf.Max(
                worldStep.magnitude,
                MinimumTransformScale);
            return worldStep.sqrMagnitude >
                   MinimumTransformScale * MinimumTransformScale
                ? worldStep / worldUnitsPerLocalUnit
                : transform.TransformDirection(localDirection).normalized;
        }

        private void SetVertPoints()
        {
            SetRenderVectorArrayWithCapacity(
                VertPoints,
                vertPoints,
                shaderVertPoints,
                ref reserveShaderVertexCapacity);
        }
    }
}
